using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using DiskWise.Core.Scanning;
using DiskWise.Windows.Scanning;

namespace DiskWise.Windows.Tests.Scanning;

public sealed class FolderScannerTests : IDisposable
{
    private const int Size = 65536;

    private readonly TestFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    private Task<ScanResult> Scan(string? path = null) =>
        new FolderScanner().ScanAsync(path ?? _folder.Path, null, CancellationToken.None);

    [Fact]
    public async Task Nested_folders_add_up()
    {
        _folder.File("a.bin");
        _folder.File(@"one\b.bin", 2 * Size);
        _folder.File(@"one\two\c.txt", 3 * Size);

        var result = await Scan();

        Assert.Equal(new FolderTotals(6 * Size, 6 * Size, 3), result.Root.Totals);
        Assert.Equal(5 * Size, Assert.Single(result.Root.Children).Totals.AllocatedSize);
        Assert.Equal($@"{_folder.Path}\one\two\c.txt", result.BiggestFiles[0].Path);
        Assert.Equal([".bin", ".txt"], result.FileTypes.Select(t => t.Extension).Order());
        Assert.Equal((0, 0, false), (result.UnreadableFolders, result.SkippedLinks, result.IsApproximate));
    }

    [Fact]
    public async Task Hard_links_to_one_file_are_counted_once()
    {
        var file = _folder.File("a.bin");
        Directory.CreateDirectory($@"{_folder.Path}\other");
        Assert.True(CreateHardLink($@"{_folder.Path}\other\b.bin", file, 0));

        var result = await Scan();

        Assert.Equal(new FolderTotals(Size, Size, 1), result.Root.Totals);
        Assert.Single(result.BiggestFiles);
    }

    [Fact]
    public async Task Junction_to_a_parent_is_not_entered()
    {
        _folder.File(@"sub\a.bin");
        TestFolder.Run("cmd", "/c", "mklink", "/J", $@"{_folder.Path}\sub\loop", _folder.Path);

        var result = await Scan();

        Assert.Equal(Size, result.Root.Totals.AllocatedSize);
        Assert.Equal(1, result.SkippedLinks);
    }

    [Fact]
    public async Task Junction_to_another_place_is_not_counted()
    {
        using var outside = new TestFolder();
        outside.File("big.bin", 4 * Size);
        TestFolder.Run("cmd", "/c", "mklink", "/J", $@"{_folder.Path}\link", outside.Path);

        Assert.Equal(0, (await Scan()).Root.Totals.AllocatedSize);

        // Choosing the junction itself must not follow it either.
        var chosen = await Scan($@"{_folder.Path}\link");
        Assert.Equal((0, 1), (chosen.Root.Totals.AllocatedSize, chosen.SkippedLinks));
    }

    [Fact]
    public async Task Folder_without_permission_is_counted_and_the_scan_continues()
    {
        _folder.File(@"denied\a.bin");
        _folder.File(@"open\b.bin");
        var denied = new DirectoryInfo($@"{_folder.Path}\denied");
        var rule = new FileSystemAccessRule(
            WindowsIdentity.GetCurrent().User!, FileSystemRights.ListDirectory, AccessControlType.Deny);
        var security = denied.GetAccessControl();
        security.AddAccessRule(rule);
        denied.SetAccessControl(security);

        try
        {
            var result = await Scan();

            Assert.Equal(1, result.UnreadableFolders);
            Assert.Equal(Size, result.Root.Totals.AllocatedSize);
            Assert.False(result.Root.Children.Single(c => c.Name == "denied").IsReadable);
        }
        finally
        {
            security.RemoveAccessRule(rule);
            denied.SetAccessControl(security);
        }
    }

    [Fact]
    public async Task Long_paths_and_unusual_names_are_scanned_exactly()
    {
        var deep = string.Join('\\', Enumerable.Repeat(new string('d', 100), 4));
        _folder.File($@"{deep}\long.bin");
        _folder.File(@"dot.\space \file.", 2 * Size);

        var result = await Scan();

        Assert.Equal(3 * Size, result.Root.Totals.AllocatedSize);
        Assert.Equal(
            [$@"{_folder.Path}\dot.\space \file.", $@"{_folder.Path}\{deep}\long.bin"],
            result.BiggestFiles.Select(f => f.Path));
    }

    [Fact]
    public async Task Compressed_file_counts_the_space_it_really_uses()
    {
        var path = $@"{_folder.Path}\zeros.bin";
        File.WriteAllBytes(path, new byte[16 * Size]);
        TestFolder.Run("compact", "/c", path);

        var totals = (await Scan()).Root.Totals;

        Assert.Equal(16 * Size, totals.LogicalSize);
        Assert.True(totals.AllocatedSize < totals.LogicalSize / 2);
    }

    [Fact]
    public async Task Folder_removed_during_the_scan_is_not_an_error()
    {
        _folder.File(@"gone\a.bin");
        _folder.File("b.bin");
        var scanner = new FolderScanner((path, token) =>
        {
            if (path.EndsWith("gone", StringComparison.Ordinal))
            {
                Directory.Delete(path, recursive: true);
            }

            return FolderLister.List(path, token);
        });

        var result = await scanner.ScanAsync(_folder.Path, null, CancellationToken.None);

        Assert.Equal((Size, 0), (result.Root.Totals.AllocatedSize, result.UnreadableFolders));
    }

    [Fact]
    public async Task Missing_start_folder_is_reported()
    {
        var result = await Scan($@"{_folder.Path}\nothing");

        Assert.False(result.Root.IsReadable);
        Assert.Equal(1, result.UnreadableFolders);
    }

    [Fact]
    public async Task Cancel_during_a_scan_gives_no_result()
    {
        for (var i = 0; i < 20; i++)
        {
            _folder.File($@"{i}\a.bin", 1);
        }

        using var source = new CancellationTokenSource();
        var listed = 0;
        var scanner = new FolderScanner((path, token) =>
        {
            if (Interlocked.Increment(ref listed) == 3)
            {
                source.Cancel();
            }

            return FolderLister.List(path, token);
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => scanner.ScanAsync(_folder.Path, null, source.Token));
        Assert.True(listed < 20);
    }

    [Fact]
    public async Task Unexpected_problem_stops_the_scan_instead_of_hanging()
    {
        var scanner = new FolderScanner((_, _) => throw new InvalidOperationException("broken"));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => scanner.ScanAsync(_folder.Path, null, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task Online_only_files_are_counted_and_online_only_folders_are_not_opened()
    {
        const FileAttributes Recall = (FileAttributes)0x400000;
        var opened = new ConcurrentBag<string>();
        var scanner = new FolderScanner((path, _) =>
        {
            opened.Add(path);
            if (opened.Count > 1)
            {
                return new FolderListing([], ListingStatus.Complete, IsApproximate: false);
            }

            return new FolderListing(
                [
                    new("cloud.bin", 5000, 0, FileAttributes.Normal | Recall, 0, 1),
                    new("cloud", 0, 0, FileAttributes.Directory | Recall, 0, 2),
                ],
                ListingStatus.Complete,
                IsApproximate: false);
        });

        var result = await scanner.ScanAsync(_folder.Path, null, CancellationToken.None);

        Assert.Single(opened);
        Assert.Equal((1, 1), (result.OnlineOnlyFiles, result.OnlineOnlyFolders));
        Assert.Equal(new FolderTotals(0, 5000, 1), result.Root.Totals);
    }

    [Fact]
    public async Task Drive_without_exact_sizes_is_marked_approximate()
    {
        _folder.File("a.bin");

        var result = await new FolderScanner(FolderLister.ListSimple).ScanAsync(_folder.Path, null, CancellationToken.None);

        Assert.True(result.IsApproximate);
        Assert.Equal(Size, result.Root.Totals.AllocatedSize);
    }

    [Fact]
    public async Task Final_progress_matches_the_result()
    {
        _folder.File(@"one\a.bin");
        _folder.File("b.bin");
        var reports = new Reports();

        await new FolderScanner().ScanAsync(_folder.Path, reports, CancellationToken.None);

        var last = reports.Items.Last();
        Assert.Equal((2, 2, 2 * Size), (last.Files, last.Folders, last.AllocatedSize));
    }

    private sealed class Reports : IProgress<ScanProgress>
    {
        public ConcurrentQueue<ScanProgress> Items { get; } = new();

        public void Report(ScanProgress value) => Items.Enqueue(value);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateHardLinkW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateHardLink(string newName, string existing, nint security);
}
