using System.Globalization;
using DiskWise.App.ViewModels;
using DiskWise.Core.Cleanup;
using DiskWise.Core.Disks;
using DiskWise.Core.Operations;

namespace DiskWise.App.Tests;

public sealed class HomeViewModelTests : ICleanupAnalyzer, IExclusions, IFileRemover, IOrganizePlanner, IFileMover
{
    private const long GB = SpaceFakes.GB;
    private const long MB = 1024 * 1024;

    private readonly SpaceFakes _fakes = new();
    private readonly List<string> _pages = [];
    private readonly List<string> _changes = [];
    private readonly FakeDiskInfoProvider _disks;
    private List<DriveSummary> _drives = [new("C:", null, 200 * GB, 90 * GB), new("D:", "Data", 50 * GB, 40 * GB)];
    private List<(string Rule, long Size, string? Note)> _groups = [("user-temp", 800 * MB, null), ("old-installers", 3 * GB, null)];
    private Func<CancellationToken, Task>? _duringCheck;
    private bool _accept;
    private bool _failDrives;
    private string? _previewed;

    private readonly SpaceViewModel _space;
    private readonly CleanViewModel _clean;
    private readonly OrganizeViewModel _organize;

    public HomeViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        _disks = new(() => _failDrives ? throw new InvalidOperationException() : new DiskReport(_drives, [], true));
        _space = _fakes.Create(disks: _disks);
        _clean = new(this, this, this, () => @"C:\Sample", Ask);
        _organize = new(this, () => null, this, Ask);
    }

    private bool Ask(Confirmation question)
    {
        _changes.Add(question.Question);
        return _accept;
    }

    private async Task<HomeViewModel> Home(string windowsDrive = "C:")
    {
        var overview = new OverviewViewModel(_disks);
        var home = new HomeViewModel(overview, _space, _clean, _organize, windowsDrive);
        home.PageRequested += _pages.Add;
        await overview.LoadCommand.ExecuteAsync(null);
        await _space.LoadCommand.ExecuteAsync(null);
        return home;
    }

    [Fact]
    public async Task Opening_home_starts_nothing()
    {
        await Home();
        Assert.Empty(_fakes.Scanned);
        Assert.Equal(CleanState.NotChecked, _clean.State);
        Assert.Null(_previewed);
    }

    [Fact]
    public async Task Before_a_scan()
    {
        var home = await Home();
        Assert.Equal("Windows drive (C:)", home.WindowsTitle);
        var part = Assert.Single(home.Parts);
        Assert.Equal(("Used", 110 * GB, 0.55), (part.Name, part.Size, Math.Round(part.Share, 4)));
        Assert.Equal("Scan to see what is using this space", home.ScanText);
        Assert.Equal("Scan C:", home.ScanButton);
        Assert.True(home.ScanIsMain);
        Assert.False(home.HasScan);
        Assert.Equal("110.0 GB used of 200.0 GB, 90.0 GB free", home.UsageLabel);
    }

    [Fact]
    public async Task After_a_scan()
    {
        var home = await Home();
        await _space.ScanCommand.ExecuteAsync(null);
        Assert.Equal([("Big", 60 * GB), ("root.bin", 30 * GB), ("Small", 10 * GB), ("Other", 10 * GB)],
            home.Parts.Select(p => (p.Name, p.Size)));
        Assert.Equal(0.55, home.Parts.Sum(p => p.Share), 4);
        Assert.Equal($"Scanned at {_space.FindScan("C:")!.Time:t}", home.ScanText);
        Assert.Equal("See space used", home.ScanButton);
        Assert.True(home.HasScan);
        Assert.False(home.ScanIsMain);
        Assert.EndsWith("Big 60.0 GB, root.bin 30.0 GB, Small 10.0 GB, Other 10.0 GB", home.UsageLabel);
    }

    [Fact]
    public async Task Other_is_never_negative()
    {
        _drives = [new("C:", null, 200 * GB, 120 * GB)];
        var home = await Home();
        await _space.ScanCommand.ExecuteAsync(null);
        Assert.Equal(0, home.Parts[^1].Size);
        Assert.All(home.Parts, p => Assert.True(p.Share >= 0));
        Assert.Equal(0.4, home.Parts.Sum(p => p.Share), 4);
    }

    [Fact]
    public async Task Uses_the_real_windows_drive()
    {
        var home = await Home("D:");
        Assert.Equal("D:", home.WindowsDrive!.Name);
        Assert.Equal(["C:"], home.OtherDrives.Select(d => d.Name));
        Assert.Equal("Scan D:", home.ScanButton);
    }

    [Fact]
    public async Task Windows_drive_without_a_size()
    {
        _drives = [new("C:", null, null, null)];
        var home = await Home();
        Assert.Empty(home.Parts);
        Assert.Equal("Size not available", home.UsageLabel);
        Assert.False(home.CanScan);
        Assert.False(home.ScanIsMain);
    }

    [Fact]
    public async Task Low_drives_come_first()
    {
        _drives = [new("C:", null, 100, 50), new("B:", null, 100, 50), new("D:", null, 100, 10), new("F:", null, null, null)];
        Assert.Equal(["D:", "B:", "F:"], (await Home()).OtherDrives.Select(d => d.Name));

        _drives = [new("C:", null, 100, 50), new("E:", null, 100, 30), new("D:", null, 100, 60)];
        Assert.Equal(["D:", "E:"], (await Home()).OtherDrives.Select(d => d.Name));
    }

    [Fact]
    public async Task While_scanning()
    {
        var home = await Home();
        var go = new TaskCompletionSource();
        _fakes.DuringScan = _ => go.Task;
        var scan = _space.ScanCommand.ExecuteAsync(null);
        Assert.Equal("Scanning…", home.ScanText);
        Assert.Equal("Open", home.ScanButton);
        Assert.False(home.ScanIsMain);
        home.ScanCommand.Execute(null);
        Assert.Equal(["Space used"], _pages);
        Assert.Single(_fakes.Scanned);
        go.SetResult();
        await scan;
        Assert.Equal("See space used", home.ScanButton);
    }

    [Fact]
    public async Task Scanning_another_drive_does_not_claim_to_scan_this_one()
    {
        var home = await Home();
        _space.SelectDrive("D:");
        var go = new TaskCompletionSource();
        _fakes.DuringScan = _ => go.Task;
        var scan = _space.ScanCommand.ExecuteAsync(null);
        Assert.Equal("Another scan is running", home.ScanText);
        Assert.Equal("Open", home.ScanButton);
        go.SetResult();
        await scan;
        Assert.Equal("Scan C:", home.ScanButton);
    }

    [Fact]
    public async Task Cancelled_scan_keeps_the_last_result()
    {
        var home = await Home();
        await _space.ScanCommand.ExecuteAsync(null);
        var before = home.Parts;
        _fakes.DuringScan = _ => throw new OperationCanceledException();
        await _space.ScanCommand.ExecuteAsync(null);
        Assert.Equal(before, home.Parts);
        Assert.Equal("See space used", home.ScanButton);
    }

    [Fact]
    public async Task Unreadable_drives_show_the_notice()
    {
        _failDrives = true;
        var home = await Home();
        Assert.Equal("Could not read your drives. Press F5 to try again.", home.Overview.Notice);
        Assert.Null(home.WindowsDrive);
        Assert.Empty(home.Parts);
        Assert.False(home.CanScan);
    }

    [Fact]
    public async Task Scan_button_opens_the_page_and_scans_the_windows_drive()
    {
        var home = await Home();
        _space.SelectDrive("D:");
        home.ScanCommand.Execute(null);
        Assert.Equal(["Space used"], _pages);
        Assert.Equal([@"C:\"], _fakes.Scanned);
    }

    [Fact]
    public async Task Clean_row_follows_the_check()
    {
        var home = await Home();
        Assert.Equal(("Not checked yet", "Check", false), (home.CleanText, home.CleanButton, home.CleanIsMain));

        var go = new TaskCompletionSource();
        _duringCheck = _ => go.Task;
        home.CleanCommand.Execute(null);
        Assert.Equal(["Clean"], _pages);
        Assert.Equal(("Checking…", "Open"), (home.CleanText, home.CleanButton));
        go.SetResult();
        await _clean.CheckCommand.ExecutionTask!;
        Assert.Equal($"800 MB found, checked at {_clean.StateTime:t}", home.CleanText);
        Assert.Equal("Review", home.CleanButton);
        Assert.True(home.CleanIsMain);
        Assert.False(home.ScanIsMain);
    }

    [Fact]
    public async Task Only_unticked_groups_are_there_to_review()
    {
        _groups = [("old-installers", 3 * GB, null)];
        var home = await Home();
        await _clean.CheckCommand.ExecuteAsync(null);
        Assert.Equal($"3.0 GB to review, checked at {_clean.StateTime:t}", home.CleanText);
        Assert.Equal("Review", home.CleanButton);
    }

    [Theory]
    [InlineData(null, "Nothing to clean")]
    [InlineData("No matching location found.", "Nothing to clean")]
    [InlineData("Close Chrome to clean this.", "Nothing to clean. Some locations were skipped.")]
    public async Task Nothing_found_ignores_the_bin_and_admits_skips(string? note, string expected)
    {
        _groups = [("chrome-cache", 0, note), ("recycle-bin", 5 * GB, null)];
        var home = await Home();
        await _clean.CheckCommand.ExecuteAsync(null);
        Assert.Equal((expected, "Check again", false), (home.CleanText, home.CleanButton, home.CleanIsMain));
    }

    [Fact]
    public async Task Cancelled_check_and_changed_exclusions_return_to_not_checked()
    {
        var home = await Home();
        _duringCheck = _ => throw new OperationCanceledException();
        await _clean.CheckCommand.ExecuteAsync(null);
        Assert.Equal("Not checked yet", home.CleanText);

        _duringCheck = null;
        await _clean.CheckCommand.ExecuteAsync(null);
        Assert.Equal("Review", home.CleanButton);
        _clean.AddCommand.Execute(null);
        Assert.Equal("Not checked yet", home.CleanText);
    }

    [Fact]
    public async Task Cleaned_only_after_approval_and_the_drives_are_read_again()
    {
        var home = await Home();
        await _clean.CheckCommand.ExecuteAsync(null);
        await _clean.CleanCommand.ExecuteAsync(null);
        Assert.Equal("Review", home.CleanButton);

        _accept = true;
        var reads = _disks.Reads;
        await _clean.CleanCommand.ExecuteAsync(null);
        Assert.Equal($"Cleaned at {_clean.StateTime:t}", home.CleanText);
        Assert.Equal("Check again", home.CleanButton);
        Assert.Equal(reads + 1, _disks.Reads);
    }

    [Fact]
    public async Task Preview_opens_downloads_but_keeps_an_open_preview()
    {
        var home = await Home();
        _organize.ChooseCommand.Execute("Desktop");
        home.OrganizeCommand.Execute(null);
        Assert.Equal(["Organize"], _pages);
        Assert.Equal(Downloads, _previewed);

        _organize.ChooseCommand.Execute("Desktop");
        await _organize.PreviewCommand.ExecuteAsync(null);
        home.OrganizeCommand.Execute(null);
        Assert.Equal(Desktop, _previewed);
        Assert.NotEmpty(_organize.Rows);
    }

    [Fact]
    public async Task Home_buttons_never_change_files()
    {
        _accept = true;
        var home = await Home();
        for (var i = 0; i < 2; i++)
        {
            home.ScanCommand.Execute(null);
            home.CleanCommand.Execute(null);
            home.OrganizeCommand.Execute(null);
            home.OpenSpaceCommand.Execute(home.OtherDrives[0]);
        }

        Assert.Empty(_changes);
        Assert.Empty(_fakes.Questions);
        Assert.Empty(_fakes.Recycled);
    }

    public async Task<IReadOnlyList<CleanupGroup>> AnalyzeAsync(
        IReadOnlyList<string> excluded, IProgress<string> progress, CancellationToken token)
    {
        if (_duringCheck is not null)
        {
            await _duringCheck(token);
        }

        var rules = CleanupRuleValidator.LoadBuiltIn().ToDictionary(r => r.Id);
        return [.. _groups.Select(g => g.Rule == "recycle-bin"
            ? new CleanupGroup(rules[g.Rule], [], g.Note, new(4, g.Size))
            : new CleanupGroup(rules[g.Rule],
                g.Size == 0 ? [] : [new(new(@"C:\Sample\" + g.Rule, new(1, 2, g.Size, 3)), null)], g.Note))];
    }

    public bool IsRunning(CleanupRule rule) => false;
    public IReadOnlyList<string> Load() => _excluded;
    private IReadOnlyList<string> _excluded = [];
    void IExclusions.Save(IReadOnlyList<string> folders) => _excluded = folders;
    public bool IsRecyclingAvailable => true;

    public Task<SkipReason?> EmptyBinAsync(BinInfo approved, CancellationToken token) => throw new InvalidOperationException();

    public Task<IReadOnlyList<FileOutcome>> RecycleAsync(
        IReadOnlyList<PlannedFile> files, CleanupFolder? folder, CancellationToken cancellationToken) => Record("recycle", files);

    public Task<IReadOnlyList<FileOutcome>> DeletePermanentlyAsync(
        IReadOnlyList<PlannedFile> files, CleanupFolder folder, CancellationToken cancellationToken) => Record("delete", files);

    private Task<IReadOnlyList<FileOutcome>> Record(string action, IReadOnlyList<PlannedFile> files)
    {
        _changes.Add(action);
        return Task.FromResult<IReadOnlyList<FileOutcome>>([.. files.Select(f => new FileOutcome(f.Path, null))]);
    }

    public string Downloads => @"C:\Downloads";
    public string Desktop => @"C:\Desktop";

    public Task<OrganizationPlan> PreviewAsync(string folder, OrganizeBy by, CancellationToken token)
    {
        _previewed = folder;
        return Task.FromResult(new OrganizationPlan([new("setup.part", null, "Unfinished download")]));
    }

    public Task<MoveRun> MoveAsync(IReadOnlyList<PlannedMove> moves, CancellationToken cancellationToken) =>
        throw new InvalidOperationException();

    public Task<IReadOnlyList<FileOutcome>> UndoAsync(string runId, CancellationToken cancellationToken) =>
        throw new InvalidOperationException();

    public Task<IReadOnlyList<RecoveredMove>> RecoverAsync(CancellationToken cancellationToken) =>
        throw new InvalidOperationException();
}
