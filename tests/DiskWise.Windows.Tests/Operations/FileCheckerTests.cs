using DiskWise.Core.Operations;
using DiskWise.Windows.Operations;
using DiskWise.Windows.Tests.Scanning;

namespace DiskWise.Windows.Tests.Operations;

public sealed class FileCheckerTests : IDisposable
{
    [Fact]
    public void Cleanup_folder_cannot_be_created_or_modified_by_public_callers()
    {
        Assert.Empty(typeof(CleanupFolder).GetConstructors());
        Assert.All(typeof(CleanupFolder).GetProperties(), property => Assert.Null(property.SetMethod));
    }

    private readonly TestFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    private async Task<FileCheck> Check(string path, string? allowed = null) =>
        (await new FileChecker().CheckAsync([path], new CleanupFolder(allowed ?? _folder.Path, false), default)).Single();

    [Fact]
    public async Task Records_the_identity_of_an_ordinary_file()
    {
        var path = _folder.File("a.txt", 1234);
        var check = await Check(path);

        Assert.Null(check.Problem);
        Assert.Equal(1234, check.Plan!.Identity.Size);
        Assert.NotEqual(default, check.Plan.Identity.FileId);
        Assert.Equal(File.GetLastWriteTimeUtc(path).ToFileTimeUtc(), check.Plan.Identity.LastWriteTime);
    }

    [Fact]
    public async Task Identity_changes_when_the_file_is_edited_or_replaced()
    {
        var path = _folder.File("a.txt", 10);
        var first = (await Check(path)).Plan!.Identity;

        File.AppendAllText(path, "more");
        var edited = (await Check(path)).Plan!.Identity;
        Assert.NotEqual(first, edited);
        Assert.True(first.IsSameFile(edited));

        // The old file keeps existing, so its number cannot be given to the new one.
        File.Move(path, path + ".old");
        _folder.File("a.txt", 10);
        Assert.False(edited.IsSameFile((await Check(path)).Plan!.Identity));
    }

    [Fact]
    public async Task App_data_is_refused_without_a_rule()
    {
        var path = _folder.File("a.txt", 10);
        var check = (await new FileChecker().CheckAsync([path], null, default)).Single();

        Assert.Equal(SkipReason.Protected, check.Problem);
        Assert.Null(check.Plan);
    }

    [Fact]
    public async Task A_folder_with_a_similar_name_is_outside_the_rule()
    {
        _folder.File(@"Temp\a.txt", 10);
        var path = _folder.File(@"Temp2\a.txt", 10);
        Assert.Equal(SkipReason.OutsideRule, (await Check(path, $@"{_folder.Path}\Temp")).Problem);
    }

    [Fact]
    public async Task A_missing_destination_folder_is_not_created_by_a_check()
    {
        var source = _folder.File("source.txt", 10);
        var identity = (await Check(source)).Plan!.Identity;
        var missing = System.IO.Path.Combine(_folder.Path, "missing");
        var destinationPath = System.IO.Path.Combine(missing, "target.txt");

        var problem = CheckedDestination.TryOpen(
            destinationPath, identity.Volume, new CleanupFolder(_folder.Path, false),
            ProtectedLocations.FromWindows(), out var destination);

        Assert.Equal(SkipReason.Missing, problem);
        Assert.Null(destination);
        Assert.False(Directory.Exists(missing));
        Assert.True(File.Exists(source));
    }

    [Fact]
    public async Task A_file_below_a_junction_is_refused()
    {
        _folder.File(@"real\a.txt", 10);
        TestFolder.Run("cmd", "/c", "mklink", "/J", $@"{_folder.Path}\link", $@"{_folder.Path}\real");
        Assert.Equal(SkipReason.Link, (await Check($@"{_folder.Path}\link\a.txt")).Problem);
    }

    [Fact]
    public async Task A_folder_or_missing_file_is_refused()
    {
        _folder.File(@"sub\a.txt", 10);
        Assert.Equal(SkipReason.NotAFile, (await Check($@"{_folder.Path}\sub")).Problem);
        Assert.Equal(SkipReason.Missing, (await Check($@"{_folder.Path}\none.txt")).Problem);
        Assert.Equal(SkipReason.Missing, (await Check($@"{_folder.Path}\none\a.txt")).Problem);
    }

    [Fact]
    public async Task An_unclear_path_is_refused() =>
        Assert.Equal(SkipReason.UnsafePath, (await Check($@"{_folder.Path}\..\a.txt")).Problem);

    [Fact]
    public async Task An_online_only_file_is_refused()
    {
        var path = _folder.File("a.txt", 10);
        File.SetAttributes(path, FileAttributes.Offline);
        Assert.Equal(SkipReason.OnlineOnly, (await Check(path)).Problem);
    }

    [Fact]
    public async Task A_name_ending_in_a_dot_is_not_mistaken_for_its_neighbour()
    {
        _folder.File("a", 10);
        _folder.File("a.", 20);
        Assert.Equal(20, (await Check($@"{_folder.Path}\a.")).Plan!.Identity.Size);
    }

    [Fact]
    public async Task A_short_name_is_refused_because_it_hides_the_real_one()
    {
        var path = _folder.File("a long file name.txt", 10);
        var buffer = new char[1024];
        var length = NativeFile.GetShortPathName(path, buffer, buffer.Length);
        var shortPath = $@"{_folder.Path}\{Path.GetFileName(new string(buffer, 0, length))}";
        if (!Path.GetFileName(shortPath).Contains('~'))
        {
            Skip.Test("This drive does not make short names.");
        }

        Assert.Equal(SkipReason.UnsafePath, (await Check(shortPath)).Problem);
    }
}
