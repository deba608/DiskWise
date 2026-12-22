using DiskWise.Core.Operations;
using DiskWise.Windows.Operations;
using DiskWise.Windows.Tests.Scanning;
using Microsoft.Win32.SafeHandles;

namespace DiskWise.Windows.Tests.Operations;

public sealed class FileRemoverTests : IDisposable
{
    private readonly TestFolder _folder = new();
    private readonly FileRemover _remover = new();

    private CleanupFolder Permanent => new(_folder.Path, true);

    private CleanupFolder RecycleOnly => new(_folder.Path, false);

    public void Dispose() => _folder.Dispose();

    private async Task<PlannedFile> Plan(string path) =>
        (await new FileChecker().CheckAsync([path], RecycleOnly, default)).Single().Plan!;

    private async Task<SkipReason?> Delete(PlannedFile file) =>
        (await _remover.DeletePermanentlyAsync([file], Permanent, default)).Single().Problem;

    private async Task<SkipReason?> Recycle(PlannedFile file) =>
        (await _remover.RecycleAsync([file], RecycleOnly, default)).Single().Problem;

    [Fact]
    public async Task A_file_swapped_in_after_the_last_check_is_never_recycled()
    {
        // Another program renames the checked file away and puts a different one in its place,
        // after the last identity check and before Windows acts on the path.
        var path = _folder.File("a.txt", 10);
        var replacement = _folder.File("replacement.txt", 20);
        var moved = $@"{_folder.Path}\moved.txt";
        var plan = await Plan(path);
        using var trackedReplacement = NativeFile.OpenForChecking(replacement[4..]);
        var swapper = new FileRemover(_ =>
        {
            File.Move(path, moved);
            File.Move(replacement, path);
        });

        var outcome = (await swapper.RecycleAsync([plan], RecycleOnly, default)).Single();

        try
        {
            // Windows recycled the replacement, and DiskWise put it straight back.
            Assert.Equal(SkipReason.Changed, outcome.Problem);
            Assert.Equal(20, new FileInfo(path).Length);
            Assert.Equal(10, new FileInfo(moved).Length);
            Assert.DoesNotContain(
                @"\$Recycle.Bin\", NativeFile.ReadRealPath(trackedReplacement), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            RemoveOwnFileFromBin(trackedReplacement);
        }
    }

    [Fact]
    public async Task A_file_recycled_by_mistake_never_overwrites_a_file_that_took_its_name()
    {
        var path = _folder.File("a.txt", 10);
        var replacement = _folder.File("replacement.txt", 20);
        var plan = await Plan(path);
        using var trackedReplacement = NativeFile.OpenForChecking(replacement[4..]);
        var swapper = new FileRemover(
            _ =>
            {
                File.Move(path, $@"{_folder.Path}\moved.txt");
                File.Move(replacement, path);
            },
            _ => File.WriteAllBytes(path, new byte[30]));

        var outcome = (await swapper.RecycleAsync([plan], RecycleOnly, default)).Single();

        try
        {
            // The file that took the name again is kept, and the recycled one stays in the bin for the user to restore.
            Assert.Equal(SkipReason.ReplacedAndRecycled, outcome.Problem);
            Assert.Equal(30, new FileInfo(path).Length);
            Assert.Contains(
                @"\$Recycle.Bin\", NativeFile.ReadRealPath(trackedReplacement), StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            RemoveOwnFileFromBin(trackedReplacement);
        }
    }

    [Fact]
    public async Task Permanent_delete_removes_only_the_planned_file()
    {
        var chosen = _folder.File("a.", 10);
        var neighbour = _folder.File("a", 10);

        Assert.Null(await Delete(await Plan(chosen)));

        Assert.False(File.Exists(chosen));
        Assert.True(File.Exists(neighbour));
    }

    [Fact]
    public async Task Permanent_delete_needs_a_permanent_rule()
    {
        var path = _folder.File("a.txt", 10);
        var plan = await Plan(path);

        await Assert.ThrowsAsync<ArgumentException>(() => _remover.DeletePermanentlyAsync([plan], RecycleOnly, default));
        Assert.True(File.Exists(path));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_edited_file_is_left_alone(bool permanent)
    {
        var path = _folder.File("a.txt", 10);
        var plan = await Plan(path);
        File.AppendAllText(path, "new work");

        Assert.Equal(SkipReason.Changed, permanent ? await Delete(plan) : await Recycle(plan));
        Assert.True(File.Exists(path));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_different_file_with_the_same_name_is_left_alone(bool permanent)
    {
        var path = _folder.File("a.txt", 10);
        var plan = await Plan(path);
        var time = File.GetLastWriteTimeUtc(path);
        File.Move(path, path + ".old");
        _folder.File("a.txt", 10);
        File.SetLastWriteTimeUtc(path, time);

        Assert.Equal(SkipReason.Changed, permanent ? await Delete(plan) : await Recycle(plan));
        Assert.True(File.Exists(path));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_folder_replaced_by_a_junction_is_refused(bool permanent)
    {
        var path = _folder.File(@"sub\a.txt", 10);
        var plan = await Plan(path);
        Directory.Move($@"{_folder.Path}\sub", $@"{_folder.Path}\real");
        TestFolder.Run("cmd", "/c", "mklink", "/J", $@"{_folder.Path}\sub", $@"{_folder.Path}\real");

        Assert.Equal(SkipReason.Link, permanent ? await Delete(plan) : await Recycle(plan));
        Assert.True(File.Exists($@"{_folder.Path}\real\a.txt"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_file_in_use_is_left_alone(bool permanent)
    {
        var path = _folder.File("a.txt", 10);
        var plan = await Plan(path);
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.Equal(SkipReason.InUse, permanent ? await Delete(plan) : await Recycle(plan));
        }

        Assert.True(File.Exists(path));
    }

    [Fact]
    public async Task Permanent_delete_leaves_a_file_that_another_program_has_open_and_shares()
    {
        var path = _folder.File("a.txt", 10);
        var plan = await Plan(path);
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        {
            Assert.Equal(SkipReason.InUse, await Delete(plan));
        }

        Assert.True(File.Exists(path));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_missing_file_is_not_reported_as_removed(bool permanent)
    {
        var path = _folder.File("a.txt", 10);
        var plan = await Plan(path);
        File.Delete(path);
        Assert.Equal(SkipReason.Missing, permanent ? await Delete(plan) : await Recycle(plan));
    }

    [Fact]
    public async Task A_read_only_file_is_not_deleted_for_good()
    {
        var path = _folder.File("a.txt", 10);
        File.SetAttributes(path, FileAttributes.ReadOnly);
        var plan = await Plan(path);

        Assert.Equal(SkipReason.AccessDenied, await Delete(plan));
        Assert.True(File.Exists(path));
        File.SetAttributes(path, FileAttributes.Normal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_protected_file_is_refused_even_when_planned(bool permanent)
    {
        var path = _folder.File(@"repo\a.txt", 10);
        var plan = await Plan(path);
        _folder.File(@"repo\.git\config", 10);

        Assert.Equal(SkipReason.Protected, permanent ? await Delete(plan) : await Recycle(plan));
        Assert.True(File.Exists(path));
    }

    [Fact]
    public async Task Cancelling_keeps_the_outcomes_and_stops_before_the_next_file()
    {
        var path = _folder.File("a.txt", 10);
        var plan = await Plan(path);
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();

        Assert.Empty(await _remover.DeletePermanentlyAsync([plan], Permanent, cancel.Token));
        Assert.True(File.Exists(path));
    }

    [Fact]
    public async Task Recycling_puts_the_file_in_the_recycle_bin()
    {
        var path = _folder.File("a.txt", 10);
        var neighbour = _folder.File("a.html", 10);
        _folder.File(@"a_files\picture.png", 10);
        var plan = await Plan(path);
        using var tracked = NativeFile.OpenForChecking(plan.Path);
        var identity = NativeFile.ReadIdentity(tracked);

        var problem = await Recycle(plan);

        try
        {
            Assert.Null(problem);
            Assert.False(File.Exists(path));
            Assert.True(File.Exists(neighbour));
            Assert.Contains(@"\$Recycle.Bin\", NativeFile.ReadRealPath(tracked), StringComparison.OrdinalIgnoreCase);
            Assert.Equal(identity, NativeFile.ReadIdentity(tracked));

            // Windows keeps the original path in this second file. Without it the file could not be restored.
            Assert.Contains(plan.Path, File.ReadAllText(RestoreRecord(tracked), System.Text.Encoding.Unicode));
        }
        finally
        {
            RemoveOwnFileFromBin(tracked);
        }
    }

    [Fact]
    public async Task Recycling_a_web_page_leaves_its_folder_alone()
    {
        // File Explorer normally treats "page.html" and "page_files" as one item.
        var plan = await Plan(_folder.File("page.html", 10));
        var picture = _folder.File(@"page_files\picture.png", 10);
        using var tracked = NativeFile.OpenForChecking(plan.Path);

        var problem = await Recycle(plan);

        RemoveOwnFileFromBin(tracked);
        Assert.Null(problem);
        Assert.True(File.Exists(picture));
    }

    [Fact]
    public async Task A_file_too_big_for_the_bin_stays_where_it_is()
    {
        // A sparse file reports 4 TB but uses no space, so it can never fit in the bin.
        var path = _folder.File("huge.bin", 10);
        TestFolder.Run("fsutil", "sparse", "setflag", path[4..]);
        using (var file = new FileStream(path, FileMode.Open))
        {
            file.SetLength(4L << 40);
        }

        Assert.Equal(SkipReason.CannotRecycle, await Recycle(await Plan(path)));
        Assert.True(File.Exists(path));
    }

    [Fact]
    public async Task A_name_the_recycle_bin_cannot_keep_exactly_is_refused()
    {
        var chosen = _folder.File("a.", 10);
        var neighbour = _folder.File("a", 10);

        Assert.Equal(SkipReason.CannotRecycle, await Recycle(await Plan(chosen)));
        Assert.True(File.Exists(chosen));
        Assert.True(File.Exists(neighbour));
    }

    [Fact]
    public async Task A_very_long_path_is_refused_by_recycling_but_can_be_deleted()
    {
        var path = _folder.File($@"{new string('a', 200)}\{new string('b', 200)}.txt", 10);

        Assert.Equal(SkipReason.CannotRecycle, await Recycle(await Plan(path)));
        Assert.True(File.Exists(path));
        Assert.Null(await Delete(await Plan(path)));
        Assert.False(File.Exists(path));
    }

    private static void RemoveOwnFileFromBin(SafeFileHandle tracked)
    {
        var path = NativeFile.ReadRealPath(tracked);
        var name = Path.GetFileName(path);
        if (path is not null && path.Contains(@"\$Recycle.Bin\", StringComparison.OrdinalIgnoreCase)
            && name!.StartsWith("$R", StringComparison.OrdinalIgnoreCase))
        {
            var record = RestoreRecord(tracked);
            File.Delete(path);
            File.Delete(record);
        }
    }

    private static string RestoreRecord(SafeFileHandle tracked)
    {
        var path = NativeFile.ReadRealPath(tracked)!;
        return $@"{Path.GetDirectoryName(path)}\$I{Path.GetFileName(path)[2..]}";
    }
}
