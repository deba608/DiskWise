using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskWise.Core;
using DiskWise.Core.Disks;

namespace DiskWise.App.ViewModels;

/// <summary>One part of the used space.</summary>
/// <param name="Share">Part of the whole drive, from 0 to 1.</param>
public sealed record UsagePart(string Name, long Size, double Share)
{
    public override string ToString() => $"{Name} {SizeText.Format(Size)}";
}

/// <summary>
/// The first page: how much space there is, and what the user can do next. It only opens pages and starts reads.
/// Nothing here deletes or moves a file.
/// </summary>
public sealed partial class HomeViewModel : ObservableObject
{
    private readonly SpaceViewModel _space;
    private readonly CleanViewModel? _clean;
    private readonly OrganizeViewModel? _organize;
    private readonly string _windowsDrive;

    public HomeViewModel(OverviewViewModel overview, SpaceViewModel space, CleanViewModel? clean,
        OrganizeViewModel? organize, string windowsDrive)
    {
        Overview = overview;
        _space = space;
        _clean = clean;
        _organize = organize;
        _windowsDrive = windowsDrive;

        overview.PropertyChanged += (_, _) => Update();
        space.ScansChanged += Update;
        space.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(space.IsScanning) or nameof(space.SelectedTarget))
            {
                Update();
            }
        };
        if (clean is not null)
        {
            clean.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName != nameof(clean.State))
                {
                    return;
                }

                Update();
                if (clean.State == CleanState.Cleaned && overview.LoadCommand.CanExecute(null))
                {
                    overview.LoadCommand.Execute(null);
                }
            };
        }

        Update();
    }

    /// <summary>Asks the window to open a page, given by its name in the navigation.</summary>
    public event Action<string>? PageRequested;

    public OverviewViewModel Overview { get; }

    public string WindowsTitle => $"Windows drive ({_windowsDrive})";

    [ObservableProperty]
    public partial DriveRow? WindowsDrive { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<DriveRow> OtherDrives { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<UsagePart> Parts { get; private set; } = [];

    /// <summary>The usage bar as a sentence, read aloud by screen readers.</summary>
    [ObservableProperty]
    public partial string UsageLabel { get; private set; } = "";

    [ObservableProperty]
    public partial string ScanText { get; private set; } = "";

    [ObservableProperty]
    public partial string ScanButton { get; private set; } = "";

    [ObservableProperty]
    public partial bool CanScan { get; private set; }

    /// <summary>True once the parts say more than how much is used.</summary>
    [ObservableProperty]
    public partial bool HasScan { get; private set; }

    [ObservableProperty]
    public partial bool ScanIsMain { get; private set; }

    [ObservableProperty]
    public partial string CleanText { get; private set; } = "";

    [ObservableProperty]
    public partial string CleanButton { get; private set; } = "";

    [ObservableProperty]
    public partial bool CleanIsMain { get; private set; }

    private void Update()
    {
        var drives = Overview.Drives;
        WindowsDrive = drives.FirstOrDefault(d => d.Name == _windowsDrive);
        var others = drives.Where(d => d.Name != _windowsDrive);
        SetList(OtherDrives, [.. others.Any(d => d.Warning is not null)
            ? others.OrderBy(d => d.HasSizes ? 100 - d.UsedPercent : double.MaxValue).ThenBy(d => d.Name)
            : others.OrderBy(d => d.Name)], list => OtherDrives = list);

        (CleanText, CleanButton) = DescribeClean();
        CleanIsMain = _clean?.State == CleanState.Found;

        var scan = _space.FindScan(_windowsDrive);
        HasScan = scan is not null;
        CanScan = WindowsDrive?.HasSizes == true;
        (ScanText, ScanButton) = _space.IsScanning
            ? (_space.SelectedTarget?.DriveName == _windowsDrive ? "Scanning…" : "Another scan is running", "Open")
            : scan is null ? ("Scan to see what is using this space", $"Scan {_windowsDrive}")
            : ($"Scanned at {scan.Time:t}", "See space used");
        ScanIsMain = CanScan && scan is null && !_space.IsScanning && !CleanIsMain;

        SetList(Parts, MakeParts(WindowsDrive?.Drive, scan), list => Parts = list);
        UsageLabel = WindowsDrive is not { } drive ? ""
            : !drive.HasSizes ? drive.UsedText
            : string.Join(", ", new[] { drive.UsedText, drive.FreeText, drive.Warning }.Where(t => t is not null))
                + (scan is null ? "" : ". " + string.Join(", ", Parts));
    }

    // An equal list is kept, so the screen does not redraw or lose its place.
    private static void SetList<T>(IReadOnlyList<T> current, IReadOnlyList<T> next, Action<IReadOnlyList<T>> set)
    {
        if (!current.SequenceEqual(next))
        {
            set(next);
        }
    }

    private static IReadOnlyList<UsagePart> MakeParts(DriveSummary? drive, DriveScan? scan)
    {
        if (drive is not { UsedBytes: { } used, UsedShare: { } usedShare, TotalBytes: { } total })
        {
            return [];
        }

        if (scan is null)
        {
            return [new("Used", used, usedShare)];
        }

        // Files change during a scan, so what it found can add up to more than the drive now uses.
        var other = Math.Max(0, used - scan.Biggest.Sum(b => b.Size));
        var room = usedShare;
        var parts = new List<UsagePart>();
        foreach (var (name, size) in scan.Biggest.Append(("Other", other)))
        {
            var share = Math.Clamp((double)size / total, 0, room);
            room -= share;
            parts.Add(new(name, size, share));
        }

        return parts;
    }

    private (string Text, string Button) DescribeClean() => _clean?.State switch
    {
        CleanState.Checking => ("Checking…", "Open"),
        CleanState.Cleaning => ("Cleaning…", "Open"),
        CleanState.Cleaned => ($"Cleaned at {_clean.StateTime:t}", "Check again"),
        CleanState.NothingFound => ("Nothing to clean" + (_clean.HasSkips ? ". Some locations were skipped." : ""), "Check again"),
        CleanState.Found when _clean.DefaultBytes > 0 =>
            ($"{SizeText.Format(_clean.DefaultBytes)} found, checked at {_clean.StateTime:t}", "Review"),
        CleanState.Found => ($"{SizeText.Format(_clean.OtherBytes)} to review, checked at {_clean.StateTime:t}", "Review"),
        _ => ("Not checked yet", "Check"),
    };

    [RelayCommand]
    private void Scan()
    {
        PageRequested?.Invoke("Space used");
        if (_space.IsScanning)
        {
            return;
        }

        _space.SelectDrive(_windowsDrive);
        if (_space.FindScan(_windowsDrive) is null && _space.SelectedTarget?.DriveName == _windowsDrive
            && _space.ScanCommand.CanExecute(null))
        {
            _space.ScanCommand.Execute(null);
        }
    }

    [RelayCommand]
    private void OpenSpace(DriveRow drive)
    {
        _space.SelectDrive(drive.Name);
        PageRequested?.Invoke("Space used");
    }

    [RelayCommand]
    private void Clean()
    {
        PageRequested?.Invoke("Clean");
        if (_clean?.State is CleanState.NotChecked or CleanState.NothingFound or CleanState.Cleaned
            && _clean.CheckCommand.CanExecute(null))
        {
            _clean.CheckCommand.Execute(null);
        }
    }

    [RelayCommand]
    private void Organize()
    {
        PageRequested?.Invoke("Organize");
        if (_organize is { Idle: true, Rows.Count: 0, LastRun: null })
        {
            _organize.ChooseCommand.Execute("Downloads");
            _organize.PreviewCommand.Execute(null);
        }
    }
}
