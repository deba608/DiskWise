using System.IO;
using DiskWise.App.ViewModels;
using DiskWise.Core.Apps;
using DiskWise.Core.Disks;
using DiskWise.Core.Operations;
using DiskWise.Core.Scanning;
using DiskWise.Core.Shell;

namespace DiskWise.App.Tests;

/// <summary>A small made-up drive: C:\ with folders Big (60) and Small (10), and file root.bin (30).</summary>
internal sealed class SpaceFakes : IFolderScanner, IFolderFiles, IInstalledAppProvider, IShellActions, IFileChecker, IFileRemover
{
    public const long GB = 1024L * 1024 * 1024;

    public static readonly FileIdentity Identity = new(1, 2, 30 * GB, 3);

    public List<Confirmation> Questions { get; } = [];

    public List<PlannedFile> Recycled { get; } = [];

    public bool Confirms { get; set; } = true;

    public SkipReason? CheckProblem { get; set; }

    public SkipReason? RecycleProblem { get; set; }

    public bool IsRecyclingAvailable { get; set; } = true;

    public long UnreadableFolders { get; set; }

    public long OnlineOnlyFiles { get; set; }

    public bool IsApproximate { get; set; }

    public Func<CancellationToken, Task>? DuringScan { get; set; }

    public Task DuringRecycle { get; set; } = Task.CompletedTask;

    public List<string> Scanned { get; } = [];

    public List<string> Shown { get; } = [];

    public bool PathsExist { get; set; } = true;

    public bool FilesReadable { get; set; } = true;

    public IReadOnlyList<InstalledApp> Apps { get; set; } = [];

    public SpaceViewModel Create(string? pickedFolder = null, IDiskInfoProvider? disks = null)
    {
        disks ??= new FakeDiskInfoProvider(() => new DiskReport(
            [new("C:", null, 200 * GB, 90 * GB), new("D:", "Data", 50 * GB, 49 * GB), new("F:", null, null, null)], [], true));
        return new SpaceViewModel(disks, this, this, this, this, this, this, () => pickedFolder, question =>
        {
            Questions.Add(question);
            return Confirms;
        });
    }

    public async Task<ScanResult> ScanAsync(string path, IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
    {
        Scanned.Add(path);
        progress?.Report(new ScanProgress(1, 1, GB, path));
        if (DuringScan is not null)
        {
            await DuringScan(cancellationToken);
        }

        var root = new FolderNode(path, null);
        var big = new FolderNode("Big", root);
        var small = new FolderNode("Small", root);
        var inner = new FolderNode("Inner", big);
        root.SetContents([small, big], new(30 * GB, 30 * GB, 1), true);
        big.SetContents([inner], default, true);
        inner.SetContents([], new(60 * GB, 60 * GB, 5), true);
        small.SetContents([], new(10 * GB, 10 * GB, 2), true);
        root.AddUpTotals();

        return new ScanResult(
            root, [new(@"C:\Big\Inner\movie.mkv", 50 * GB, 50 * GB)], [new(".mkv", 50 * GB, 1), new("", 50 * GB, 7)],
            UnreadableFolders, OnlineOnlyFiles, 0, 0, IsApproximate);
    }

    public Task<FolderFiles> ListAsync(string path, CancellationToken cancellationToken) => Task.FromResult(new FolderFiles(
        FilesReadable && path == @"C:\" ? [new("root.bin", 30 * GB, 30 * GB, FileAttributes.Normal, 0, 1)] : [], FilesReadable));

    public Task<IReadOnlyList<InstalledApp>> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Apps);

    public bool ShowInFileExplorer(string path)
    {
        Shown.Add(path);
        return PathsExist;
    }

    public void OpenInstalledApps() => Shown.Add("apps");

    public Task<IReadOnlyList<FileCheck>> CheckAsync(
        IReadOnlyList<string> paths, CleanupFolder? folder, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<FileCheck>>(
            [.. paths.Select(p => new FileCheck(p, CheckProblem is null ? new(p, Identity) : null, CheckProblem))]);

    public async Task<IReadOnlyList<FileOutcome>> RecycleAsync(
        IReadOnlyList<PlannedFile> files, CleanupFolder? folder, CancellationToken cancellationToken)
    {
        await DuringRecycle;
        Recycled.AddRange(files);
        return [.. files.Select(f => new FileOutcome(f.Path, RecycleProblem))];
    }

    public Task<IReadOnlyList<FileOutcome>> DeletePermanentlyAsync(
        IReadOnlyList<PlannedFile> files, CleanupFolder folder, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("This page never deletes for good.");
}
