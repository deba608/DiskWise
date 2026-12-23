using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskWise.Core;
using DiskWise.Core.Apps;
using DiskWise.Core.Disks;
using DiskWise.Core.Operations;
using DiskWise.Core.Scanning;
using DiskWise.Core.Shell;

namespace DiskWise.App.ViewModels;

/// <summary>The "Space used" page: scan a drive or folder, then explore the result.</summary>
public sealed partial class SpaceViewModel : ObservableObject
{
    private const int TreemapRowCount = 60;

    private readonly IDiskInfoProvider _disks;
    private readonly IFolderScanner _scanner;
    private readonly IFolderFiles _files;
    private readonly IInstalledAppProvider _installedApps;
    private readonly IShellActions _shell;
    private readonly IFileChecker _checker;
    private readonly IFileRemover _remover;
    private readonly Func<string?> _pickFolder;
    private readonly Func<Confirmation, bool> _confirm;
    private readonly Dictionary<string, CompletedScan> _scans = new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, DriveScan> _driveScans = new(StringComparer.OrdinalIgnoreCase);

    private FolderNode? _folder;
    private (string Column, bool Descending) _sort = ("Size", true);

    // Raised for every folder opened, so a slow answer for an earlier folder is dropped.
    private int _openVersion;

    public SpaceViewModel(
        IDiskInfoProvider disks,
        IFolderScanner scanner,
        IFolderFiles files,
        IInstalledAppProvider installedApps,
        IShellActions shell,
        IFileChecker checker,
        IFileRemover remover,
        Func<string?> pickFolder,
        Func<Confirmation, bool> confirm)
    {
        _disks = disks;
        _scanner = scanner;
        _files = files;
        _installedApps = installedApps;
        _shell = shell;
        _checker = checker;
        _remover = remover;
        _pickFolder = pickFolder;
        _confirm = confirm;
        CancelCommand = ScanCommand.CreateCancelCommand();
    }

    public System.Windows.Input.ICommand CancelCommand { get; }

    /// <summary>Raised when a scan has finished and its result can be shown elsewhere.</summary>
    public event Action? ScansChanged;

    /// <summary>The last finished scan of a whole drive in this session, or null.</summary>
    public DriveScan? FindScan(string driveName) => _driveScans.GetValueOrDefault(driveName);

    [ObservableProperty]
    public partial IReadOnlyList<ScanTarget> Targets { get; private set; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ScanCommand))]
    public partial ScanTarget? SelectedTarget { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChooseTarget))]
    [NotifyCanExecuteChangedFor(nameof(ChooseFolderCommand))]
    public partial bool IsScanning { get; private set; }

    public bool CanChooseTarget => !IsScanning;

    [ObservableProperty]
    public partial string ProgressText { get; private set; } = "";

    [ObservableProperty]
    public partial string ProgressFolder { get; private set; } = "";

    /// <summary>A problem or outcome the user should know about, or null.</summary>
    [ObservableProperty]
    public partial string? Notice { get; private set; }

    [ObservableProperty]
    public partial bool HasResult { get; private set; }

    [ObservableProperty]
    public partial string Summary { get; private set; } = "";

    /// <summary>What the totals leave out, or empty.</summary>
    [ObservableProperty]
    public partial string Details { get; private set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<Breadcrumb> Breadcrumbs { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<SpaceRow> Rows { get; private set; } = [];

    [ObservableProperty]
    public partial SpaceRow? SelectedRow { get; set; }

    [ObservableProperty]
    public partial TreemapData Treemap { get; private set; } = TreemapData.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<BigFileRow> BiggestFiles { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<FileTypeRow> FileTypes { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<AppRow> Apps { get; private set; } = [];

    public void SelectDrive(string driveName)
    {
        if (CanChooseTarget && Targets.FirstOrDefault(t => t.DriveName == driveName) is { } target)
        {
            SelectedTarget = target;
        }
    }

    partial void OnSelectedTargetChanged(ScanTarget? value) => _ = ShowScanAsync(value);

    /// <summary>Reads the drives and apps to choose from. It does not scan.</summary>
    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var drives = await _disks.ReadDrivesAsync(cancellationToken);
            var chosenFolders = Targets.Where(t => t.DriveName is null);
            Targets =
            [
                .. drives
                    .Where(d => d.TotalBytes is not null)
                    .Select(d => new ScanTarget(d.Label is null ? d.Name : $"{d.Label} ({d.Name})", $@"{d.Name}\", d.Name)),
                .. chosenFolders,
            ];
            SelectedTarget = Targets.FirstOrDefault(t => t.Path == SelectedTarget?.Path) ?? Targets.FirstOrDefault();

            var apps = await _installedApps.ReadAsync(cancellationToken);
            Apps = [.. apps
                .OrderByDescending(a => a.EstimatedSize ?? -1)
                .ThenBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(a => new AppRow(a))];
        }
        catch (Exception problem) when (problem is not OperationCanceledException)
        {
            Notice = "Could not read your drives and apps. Restart DiskWise to try again.";
        }
    }

    private bool CanScan() => SelectedTarget is not null;

    [RelayCommand(CanExecute = nameof(CanScan))]
    private async Task ScanAsync(CancellationToken cancellationToken)
    {
        var target = SelectedTarget!;
        Notice = null;
        ProgressText = "Starting...";
        ProgressFolder = "";
        IsScanning = true;

        try
        {
            var progress = new Progress<ScanProgress>(p =>
            {
                ProgressText = $"{p.Files:N0} files, {SizeText.Format(p.AllocatedSize)} so far";
                ProgressFolder = p.CurrentFolder;
            });
            var result = await _scanner.ScanAsync(target.Path, progress, cancellationToken);
            var drive = target.DriveName is null
                ? null
                : (await _disks.ReadDrivesAsync(cancellationToken)).FirstOrDefault(d => d.Name == target.DriveName);

            var time = DateTime.Now;
            _scans[target.Path] = new CompletedScan(result, drive, time);
            if (target.DriveName is { } name)
            {
                var files = await Task.Run(() => _files.ListAsync(result.Root.Path, cancellationToken), cancellationToken);
                _driveScans[name] = new(name, time, [.. MakeRows(result.Root, files.Files)
                    .OrderByDescending(r => r.Size).Take(3).Select(r => (r.Name, r.Size))]);
                ScansChanged?.Invoke();
            }

            await ShowScanAsync(target);
        }
        catch (OperationCanceledException)
        {
            Notice = "Scan cancelled.";
        }
        catch (Exception)
        {
            Notice = "The scan stopped because of a problem. Try again.";
        }
        finally
        {
            IsScanning = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanChooseTarget))]
    private void ChooseFolder()
    {
        if (_pickFolder() is not { } path)
        {
            return;
        }

        var target = Targets.FirstOrDefault(t => string.Equals(t.Path, path, StringComparison.OrdinalIgnoreCase));
        if (target is null)
        {
            target = new ScanTarget(path, path, null);
            Targets = [.. Targets, target];
        }

        SelectedTarget = target;
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task OpenAsync(SpaceRow? row) =>
        row?.Folder is { } folder ? OpenFolderAsync(folder, null) : Task.CompletedTask;

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task GoToAsync(Breadcrumb? breadcrumb) =>
        breadcrumb is null ? Task.CompletedTask : OpenFolderAsync(breadcrumb.Folder, null);

    private bool CanGoUp() => _folder?.Parent is not null;

    [RelayCommand(CanExecute = nameof(CanGoUp), AllowConcurrentExecutions = true)]
    private Task UpAsync() =>
        _folder is { Parent: { } parent } ? OpenFolderAsync(parent, _folder) : Task.CompletedTask;

    /// <summary>Sorts by "Name" or "Size". Choosing the same column again reverses it.</summary>
    [RelayCommand]
    private async Task SortAsync(string column)
    {
        _sort = (column, _sort.Column == column ? !_sort.Descending : column == "Size");

        var (rows, sort, version) = (Rows, _sort, _openVersion);
        var sorted = await Task.Run(() => Sort(rows, sort));
        if (version == _openVersion)
        {
            var selected = SelectedRow;
            Rows = sorted;
            SelectedRow = selected;
        }
    }

    private static bool CanShow(string? path) => path is not null;

    [RelayCommand(CanExecute = nameof(CanShow))]
    private void Show(string? path) => Notice = _shell.ShowInFileExplorer(path!)
        ? null
        : "That item is no longer there. Scan again to update the list.";

    /// <summary>Checks one file, asks the user, and moves it to the Recycle Bin.</summary>
    /// <summary>Explains why the Recycle Bin button is off, or null when it is available.</summary>
    public string? RecycleUnavailableText => _remover.IsRecyclingAvailable
        ? null
        : "Not available yet. DiskWise cannot yet make sure that only the file you chose goes to the Recycle Bin.";

    internal Func<bool> CleanupRunning { get; set; } = () => false;

    private bool CanRecycle(string? path) => path is not null && _remover.IsRecyclingAvailable && !CleanupRunning();

    [RelayCommand(CanExecute = nameof(CanRecycle))]
    private async Task RecycleAsync(string? path)
    {
        var name = Path.GetFileName(path!);
        Notice = null;
        try
        {
            var check = (await _checker.CheckAsync([path!], null, CancellationToken.None))[0];
            if (check.Plan is not { } plan)
            {
                Notice = LeftAlone(name, check.Problem ?? SkipReason.Failed);
                return;
            }

            if (!_confirm(new(
                $"Move {name} to the Recycle Bin?",
                $"{plan.Path}\n{SizeText.Format(plan.Identity.Size)}\n\n"
                    + "You can restore it from the Recycle Bin. It keeps using space until you empty the bin.",
                "Move to Recycle Bin")))
            {
                return;
            }

            var outcome = (await _remover.RecycleAsync([plan], null, CancellationToken.None))[0];
            if (outcome.Problem is { } problem)
            {
                Notice = LeftAlone(name, problem);
                return;
            }

            await RemoveFromListsAsync(path!);
            Notice = $"{name} is in the Recycle Bin. Its space is freed when you empty the bin. "
                + "Scan again to update the totals.";
        }
        catch (Exception)
        {
            Notice = LeftAlone(name, SkipReason.Unconfirmed);
        }
    }

    private static string LeftAlone(string name, SkipReason reason) => reason == SkipReason.Unconfirmed
        ? $"{name}: {SkipReasonText.Format(reason)}"
        : $"{name} was left alone. {SkipReasonText.Format(reason)}";

    private async Task RemoveFromListsAsync(string path)
    {
        foreach (var (target, scan) in _scans.ToList())
        {
            _scans[target] = scan with
            {
                Result = scan.Result with { BiggestFiles = [.. scan.Result.BiggestFiles.Where(f => f.Path != path)] },
            };
        }

        BiggestFiles = [.. BiggestFiles.Where(f => f.Path != path)];
        if (_folder is { } folder)
        {
            // Files are listed from the disk each time, so this shows what is really there now.
            await OpenFolderAsync(folder, null);
        }
    }

    [RelayCommand]
    private void OpenInstalledApps() => _shell.OpenInstalledApps();

    private async Task ShowScanAsync(ScanTarget? target)
    {
        if (target is null || !_scans.TryGetValue(target.Path, out var scan))
        {
            _openVersion++;
            _folder = null;
            HasResult = false;
            Rows = [];
            Treemap = TreemapData.Empty;
            Breadcrumbs = [];
            BiggestFiles = [];
            FileTypes = [];
            return;
        }

        var result = scan.Result;
        Summary = scan.Summary;
        Details = scan.Details;
        BiggestFiles = [.. result.BiggestFiles.Select(f => new BigFileRow(f))];
        FileTypes = [.. result.FileTypes.Select(t => new FileTypeRow(t, result.Root.Totals.AllocatedSize))];
        HasResult = true;
        await OpenFolderAsync(result.Root, null);
    }

    private async Task OpenFolderAsync(FolderNode folder, FolderNode? select)
    {
        var version = ++_openVersion;
        var sort = _sort;

        // Listing and sorting a very large folder takes long enough to freeze the window, so do it elsewhere.
        var (rows, treemap, isComplete) = await Task.Run(async () =>
        {
            var files = await _files.ListAsync(folder.Path, CancellationToken.None);
            var bySize = Sort(MakeRows(folder, files.Files), ("Size", true));
            var top = bySize.Take(TreemapRowCount).Where(r => r.Size > 0).ToList();
            var map = new TreemapData(top, bySize.Skip(TreemapRowCount).Sum(r => r.Size));
            return (sort == ("Size", true) ? bySize : Sort(bySize, sort), map, files.IsComplete);
        });

        if (version != _openVersion)
        {
            return;
        }

        _folder = folder;
        Rows = rows;
        Treemap = treemap;
        Breadcrumbs = MakeBreadcrumbs(folder);
        SelectedRow = (select is null ? null : rows.FirstOrDefault(r => r.Folder == select)) ?? rows.FirstOrDefault();
        Notice = isComplete ? null : "The files in this folder could not be read.";
        UpCommand.NotifyCanExecuteChanged();
    }

    private static List<SpaceRow> MakeRows(FolderNode folder, IReadOnlyList<FolderEntry> files)
    {
        var total = folder.Totals.AllocatedSize;
        var start = folder.Path.TrimEnd('\\');
        SpaceRow Row(string name, long size, FolderNode? child) =>
            new(name, $@"{start}\{name}", size, total > 0 ? (double)size / total : 0, child);

        return
        [
            .. folder.Children.Select(c => Row(c.Name, c.Totals.AllocatedSize, c)),
            .. files.Select(f => Row(f.Name, f.AllocatedSize, null)),
        ];
    }

    private static IReadOnlyList<SpaceRow> Sort(IReadOnlyList<SpaceRow> rows, (string Column, bool Descending) sort) =>
        (sort.Column, sort.Descending) switch
        {
            ("Name", false) => [.. rows.OrderBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase)],
            ("Name", true) => [.. rows.OrderByDescending(r => r.Name, StringComparer.CurrentCultureIgnoreCase)],
            (_, false) => [.. rows.OrderBy(r => r.Size)],
            _ => [.. rows.OrderByDescending(r => r.Size)],
        };

    private static List<Breadcrumb> MakeBreadcrumbs(FolderNode folder)
    {
        var result = new List<Breadcrumb>();
        for (var node = folder; node is not null; node = node.Parent)
        {
            result.Insert(0, new Breadcrumb(node.Name.TrimEnd('\\'), node));
        }

        return result;
    }

    private sealed record CompletedScan(ScanResult Result, DriveSummary? Drive, DateTime Time)
    {
        private long Scanned => Result.Root.Totals.AllocatedSize;

        public string Summary
        {
            get
            {
                var text = $"Scanned {SizeText.Format(Scanned)} at {Time:t}.";

                // Files can change during a scan, so the difference can come out slightly below zero.
                return Drive?.UsedBytes is { } used
                    ? $"{text} Not accounted for: {SizeText.Format(Math.Max(0, used - Scanned))}."
                    : text;
            }
        }

        public string Details
        {
            get
            {
                var parts = new List<string>();
                if (Result.IsApproximate)
                {
                    parts.Add("Sizes are approximate, because this drive does not report exact ones.");
                }

                if (Drive is not null)
                {
                    parts.Add("Space not accounted for includes protected folders, restore points and Windows' own disk records.");
                }

                if (Result.UnreadableFolders > 0)
                {
                    parts.Add($"{Count(Result.UnreadableFolders, "folder")} could not be read.");
                }

                if (Result.OnlineOnlyFiles + Result.OnlineOnlyFolders > 0)
                {
                    parts.Add($"Online-only items left unopened: {Result.OnlineOnlyFiles + Result.OnlineOnlyFolders:N0}.");
                }

                return string.Join(' ', parts);
            }
        }

        private static string Count(long count, string noun) => $"{count:N0} {noun}{(count == 1 ? "" : "s")}";
    }
}
