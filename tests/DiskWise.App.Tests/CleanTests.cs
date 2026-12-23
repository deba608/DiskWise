using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using DiskWise.App.ViewModels;
using DiskWise.Core.Cleanup;
using DiskWise.Core.Disks;
using DiskWise.Core.Operations;

namespace DiskWise.App.Tests;

public sealed class CleanTests : ICleanupAnalyzer, IExclusions, IFileRemover, IOrganizePlanner, IFileMover
{
    private const long MB = 1024 * 1024;
    private const long GB = 1024 * MB;

    private readonly List<string> _actions = [];
    private List<CleanupGroup> _groups = [
        Group("user-temp", [@"C:\Sample\file.tmp"]),
        Group("old-installers", [@"C:\Downloads\file.exe"]),
        Bin(4, 50),
    ];
    private IReadOnlyList<string> _excluded = [];
    private Confirmation? _question;
    private bool _accept;
    private bool _browserOpen;
    private bool _losesResults;
    private bool _settingsFail;
    private IReadOnlyList<FileOutcome> _folders = [];
    private SkipReason? _deleteProblem = SkipReason.Changed;
    private SkipReason? _binProblem;
    private Action? _afterBatch;

    public CleanTests() => CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

    private static CleanupRule Rule(string id) => CleanupRuleValidator.LoadBuiltIn().Single(r => r.Id == id);

    private static CleanupGroup Group(string id, IEnumerable<string> paths, string? note = null, long size = 2) =>
        new(Rule(id), [.. paths.Select(p => new CleanupItem(new(p, new(1, 2, size, 3)), null))], note);

    private static CleanupGroup Bin(long count, long bytes) => new(Rule("recycle-bin"), [], null, new(count, bytes));

    private CleanViewModel Page() => new(this, this, this, () => @"C:\Sample", question =>
    {
        _question = question;
        return _accept;
    });

    private async Task<CleanViewModel> Checked()
    {
        var page = Page();
        await page.CheckCommand.ExecuteAsync(null);
        return page;
    }

    private static string[] Names(CleanViewModel page) => [.. page.Lines.Select(l => l switch
    {
        CleanHeading h => "# " + h.Text,
        CleanRow r => r.Name,
        CleanFile f => "  " + f.Path,
        CleanNote n => "  " + n.Text,
        CleanBin => "bin",
        CleanFold f => f.Text,
        ResultLine r => r.Text,
        _ => l.ToString()!,
    })];

    [Fact]
    public async Task Reviews_exact_paths_and_cancel_leaves_the_plan_intact()
    {
        var page = await Checked();
        Assert.True(page.Rows[0].Selected);
        Assert.False(page.Rows[1].Selected);
        page.Rows[0].IsOpen = true;
        Assert.Equal(@"C:\Sample\file.tmp", Assert.Single(page.Lines.OfType<CleanFile>()).Path);
        await page.CleanCommand.ExecuteAsync(null);
        Assert.Contains("cannot be undone", _question!.Details);
        Assert.True(_question.Permanent);
        Assert.Empty(_actions);
        Assert.True(page.Rows[0].Selected);
        Assert.True(page.Rows[0].IsOpen);
        Assert.Equal(CleanState.Found, page.State);
    }

    [Fact]
    public async Task Mixed_confirmation_and_results_distinguish_actions_and_skips()
    {
        var page = await Checked();
        page.Rows[1].Selected = true;
        _accept = true;
        await page.CleanCommand.ExecuteAsync(null);
        Assert.Contains("Permanently delete 1", _question!.Details);
        Assert.Contains("Move 1", _question.Details);
        Assert.True(_question.Permanent);
        Assert.Equal(["delete", "recycle"], _actions);
        Assert.Equal("Moved 1 file to the Recycle Bin", page.Results[0].Title);
        Assert.Contains("changed", page.Results[1].Title);
        Assert.Contains("Recycled 1", page.Status);
        Assert.Empty(page.Rows);
    }

    [Fact]
    public async Task Recycling_alone_is_not_marked_as_permanent()
    {
        var page = await Checked();
        page.Rows[0].Selected = false;
        page.Rows[1].Selected = true;
        await page.CleanCommand.ExecuteAsync(null);
        Assert.Equal("Move to Recycle Bin", _question!.Action);
        Assert.False(_question.Permanent);
    }

    [Fact]
    public async Task Bin_is_separate()
    {
        var page = await Checked();
        page.Rows[1].Selected = true;
        await page.EmptyBinCommand.ExecuteAsync(null);
        Assert.Contains("entire bin", _question!.Details);
        Assert.True(_question.Permanent);
        Assert.Empty(_actions);

        _accept = true;
        await page.CleanCommand.ExecuteAsync(null);
        Assert.DoesNotContain("entire bin", _question!.Details);
        Assert.DoesNotContain("bin", _actions);

        await page.CheckCommand.ExecuteAsync(null);
        _actions.Clear();
        await page.EmptyBinCommand.ExecuteAsync(null);
        Assert.Equal(["bin"], _actions);
        Assert.Equal("Emptied the Recycle Bin: 4 items", Assert.Single(page.Results).Title);
        Assert.Equal(CleanState.Cleaned, page.State);
    }

    [Theory]
    [InlineData(SkipReason.Unconfirmed)]
    [InlineData(SkipReason.Failed)]
    public async Task Bin_that_may_be_empty_is_not_called_untouched(SkipReason problem)
    {
        _binProblem = problem;
        _accept = true;
        var page = await Checked();
        await page.EmptyBinCommand.ExecuteAsync(null);
        Assert.Equal("The Recycle Bin was not confirmed empty. Check it in Windows.", Assert.Single(page.Results).Title);
    }

    [Fact]
    public async Task Bin_that_was_not_emptied_says_why()
    {
        _binProblem = SkipReason.Changed;
        _accept = true;
        var page = await Checked();
        await page.EmptyBinCommand.ExecuteAsync(null);
        Assert.StartsWith("The Recycle Bin was not emptied. It changed", Assert.Single(page.Results).Title);
        Assert.Equal(CleanState.NotChecked, page.State);
        Assert.True(page.ShowList);
    }

    [Fact]
    public async Task Changing_exclusions_clears_an_open_group()
    {
        var page = await Checked();
        page.Rows[0].IsOpen = true;
        page.AddCommand.Execute(null);
        Assert.Empty(page.Rows);
        Assert.Empty(page.Lines);
        Assert.Equal(CleanState.NotChecked, page.State);
        Assert.False(page.CleanCommand.CanExecute(null));
        Assert.False(page.EmptyBinCommand.CanExecute(null));
        Assert.Equal("Excluded folders (1)", page.ExcludedText);
        Assert.Equal(@"C:\Sample", Assert.Single(_excluded));
        page.RemoveCommand.Execute(_excluded[0]);
        Assert.Empty(_excluded);
        Assert.Equal("Excluded folders", page.ExcludedText);
    }

    [Fact]
    public async Task Groups_sit_under_what_will_happen()
    {
        _groups = [Group("user-temp", ["a"]), Group("old-installers", ["b"]), Group("edge-cache", ["c"]), Bin(4, 50)];
        Assert.Equal(["# Deleted permanently", "Temporary files", "Edge cache",
            "# Moved to the Recycle Bin", "Old installers", "# Recycle Bin", "bin"], Names(await Checked()));
    }

    [Fact]
    public async Task Opening_a_group_adds_its_exact_files()
    {
        _groups = [Group("user-temp", ["a", "b"], "Skipped 2 missing items."), Group("edge-cache", ["c"])];
        var page = await Checked();
        page.SelectedLine = page.Rows[0];
        page.Rows[0].IsOpen = true;
        Assert.Equal(["# Deleted permanently", "Temporary files", "  Skipped 2 missing items.", "  a", "  b", "Edge cache"],
            Names(page));
        Assert.Same(page.Rows[0], page.SelectedLine);

        page.SelectedLine = page.Lines[3];
        page.Rows[0].IsOpen = false;
        Assert.Equal(["# Deleted permanently", "Temporary files", "Edge cache"], Names(page));
        Assert.Same(page.Rows[0], page.SelectedLine);
    }

    [Fact]
    public async Task Empty_groups_fold_and_keep_skips_visible()
    {
        _groups = [Group("user-temp", ["a"]), Group("crash-dumps", []), Group("error-reports", [], "Skipped 1 missing items."),
            Group("shader-cache", [], "Could not check this group. Try again."), Group("firefox-cache", [], "No matching location found."),
            Group("partial-downloads", []), Bin(0, 0)];
        var page = await Checked();
        var fold = Assert.IsType<CleanFold>(page.Lines[^1]);
        Assert.Equal("6 groups have nothing to clean. 2 of them have skipped locations.", fold.Text);
        Assert.Equal(3, page.Lines.Count);
        fold.IsOpen = true;
        Assert.Equal(9, page.Lines.Count);
        Assert.Equal("Could not check this group. Try again.", page.Rows[3].Details);
        Assert.False(page.Rows[3].CanTick);
        page.Rows[3].Toggle();
        Assert.False(page.Rows[3].Selected);
    }

    [Theory]
    [InlineData(null, "1 group has nothing to clean.")]
    [InlineData("Skipped 1 missing items.", "1 group has nothing to clean. It has skipped locations.")]
    public async Task One_empty_group_reads_well(string? note, string expected)
    {
        _groups = [Group("crash-dumps", [], note)];
        Assert.Equal([expected], Names(await Checked()));
    }

    [Fact]
    public async Task Waiting_for_a_browser_stays_visible()
    {
        _groups = [Group("chrome-cache", [], "Close Chrome to clean this.")];
        var page = await Checked();
        Assert.Equal(["# Deleted permanently", "Chrome cache"], Names(page));
        Assert.Equal("Close Chrome to clean this.", page.Rows[0].Details);
        Assert.False(page.Rows[0].CanTick);
    }

    [Fact]
    public async Task Effect_covers_each_mix()
    {
        _groups = [Group("user-temp", ["a"], size: 300 * MB), Group("old-installers", ["b"], size: 3 * GB)];
        var page = await Checked();
        Assert.Equal(("300 MB selected.", "Permanent, cannot be undone."), (page.Summary, page.Effect));
        page.Rows[1].Toggle();
        Assert.Equal("300 MB permanent, 3.0 GB to the Recycle Bin.", page.Effect);
        page.Rows[0].Toggle();
        Assert.Equal("Goes to the Recycle Bin.", page.Effect);
        page.Rows[1].Toggle();
        Assert.Equal(("Nothing selected.", ""), (page.Summary, page.Effect));
        Assert.False(page.CleanCommand.CanExecute(null));
    }

    [Fact]
    public async Task Rows_are_spoken_with_their_state()
    {
        var row = (await Checked()).Rows[0];
        Assert.StartsWith("Temporary files, ticked, closed, 1 file, 2 bytes. Deleted permanently.", row.Spoken);
        row.IsOpen = true;
        row.Selected = false;
        Assert.StartsWith("Temporary files, not ticked, open, 1 file", row.Spoken);
    }

    [Fact]
    public async Task Results_group_skips_by_reason()
    {
        _accept = true;
        _groups = [Group("user-temp", ["a", "b"])];
        var page = await Checked();
        await page.CleanCommand.ExecuteAsync(null);
        var skipped = Assert.Single(page.Results);
        Assert.StartsWith("2 skipped: It changed after you chose it.", skipped.Title);
        Assert.Equal(["a", "b"], skipped.Paths);

        // Nothing was removed, so Home must not say "Cleaned", but the reasons are still shown.
        Assert.Equal(CleanState.NotChecked, page.State);
        Assert.True(page.ShowList);
        var line = Assert.IsType<ResultLine>(Assert.Single(page.Lines));
        line.IsOpen = true;
        Assert.Equal(["a", "b"], page.Lines.OfType<PathLine>().Select(p => p.Path));
    }

    [Fact]
    public async Task Cancel_counts_files_never_reached()
    {
        _accept = true;
        _deleteProblem = null;
        _groups = [Group("user-temp", Enumerable.Range(0, 150).Select(i => $"f{i}")), Group("edge-cache", Enumerable.Range(0, 50).Select(i => $"e{i}"))];
        var page = await Checked();
        _afterBatch = () => page.CancelCommand.Execute(null);
        await page.CleanCommand.ExecuteAsync(null);
        Assert.Equal(["Permanently deleted 64 files", "136 not processed: You stopped before these files."], page.Results.Select(r => r.Title));
        Assert.Equal(136, page.Results[1].Paths.Count);
        Assert.StartsWith("Stopped.", page.Status);
        Assert.Contains("unconfirmed 136", page.Status);
    }

    [Fact]
    public async Task Opened_browser_stops_its_group_and_says_so()
    {
        _accept = true;
        _browserOpen = true;
        _groups = [Group("edge-cache", ["a", "b"])];
        var page = await Checked();
        await page.CleanCommand.ExecuteAsync(null);
        Assert.Empty(_actions);
        Assert.Equal("2 skipped: The browser is open.", Assert.Single(page.Results).Title);
    }

    [Fact]
    public async Task Missing_result_is_not_blamed_on_the_user()
    {
        _accept = true;
        _losesResults = true;
        _groups = [Group("user-temp", ["a"])];
        var page = await Checked();
        await page.CleanCommand.ExecuteAsync(null);
        Assert.Equal("1 not confirmed: Windows did not confirm the result. Check these files.", Assert.Single(page.Results).Title);
    }

    [Fact]
    public async Task Unconfirmed_file_is_not_called_skipped()
    {
        _accept = true;
        _deleteProblem = SkipReason.Unconfirmed;
        _groups = [Group("user-temp", ["a"])];
        var page = await Checked();
        await page.CleanCommand.ExecuteAsync(null);
        Assert.Equal("1 not confirmed: Windows did not confirm the result. Check these files.", Assert.Single(page.Results).Title);
    }

    [Fact]
    public async Task Unconfirmed_folder_is_not_called_kept()
    {
        _accept = true;
        _deleteProblem = null;
        _folders = [new("a", SkipReason.Unconfirmed), new("b", SkipReason.AccessDenied)];
        var group = Group("user-temp", ["f"]);
        // Only DiskWise.Windows may make a real one. The remover here is a fake, so an empty one is enough.
        var folder = (CleanupFolder)RuntimeHelpers.GetUninitializedObject(typeof(CleanupFolder));
        _groups = [group with { Items = [group.Items[0] with { Folder = folder }] }];
        var page = await Checked();
        await page.CleanCommand.ExecuteAsync(null);
        Assert.Equal(["Permanently deleted 1 file",
            "1 folder not confirmed: Windows did not confirm the result. Check these folders.",
            "Kept 1 folder: Windows does not let you change it."], page.Results.Select(g => g.Title));
    }

    [Fact]
    public async Task Unreadable_settings_stop_a_clean_before_it_starts()
    {
        _accept = true;
        var page = await Checked();
        _actions.Clear();
        _question = null;
        _settingsFail = true;
        await page.CleanCommand.ExecuteAsync(null);
        Assert.Null(_question);
        Assert.Empty(_actions);
        Assert.Empty(page.Results);
        Assert.StartsWith("Could not read excluded folders.", page.Status);
    }

    [Fact]
    public async Task Files_with_an_unknown_result_are_never_called_untouched()
    {
        _accept = true;
        _groups = [Group("user-temp", ["a"])];
        _afterBatch = () => throw new InvalidOperationException("raw detail");
        var page = await Checked();
        await page.CleanCommand.ExecuteAsync(null);
        Assert.Equal("1 not confirmed: Cleaning stopped early. Check these files.", Assert.Single(page.Results).Title);
        Assert.DoesNotContain("raw detail", page.Status);
    }

    [Fact]
    public async Task Blocked_reason_names_the_other_task()
    {
        var clean = await Checked();
        var organize = new OrganizeViewModel(this, () => null, this, _ => false);
        var fakes = new SpaceFakes();
        var space = fakes.Create();
        _ = new ShellViewModel(new OverviewViewModel(new FakeDiskInfoProvider(() => new DiskReport([], [], true))),
            space, "C:", clean, organize);
        Assert.Null(clean.BlockedReason);

        var preview = organize.PreviewCommand.ExecuteAsync(null);
        Assert.Equal("Available when organizing finishes.", clean.BlockedReason);
        Assert.Equal("Available when organizing finishes.", space.BlockedReason);
        Assert.False(space.RecycleCommand.CanExecute(@"C:\root.bin"));
        Assert.False(clean.CleanCommand.CanExecute(null));
        Assert.False(clean.EmptyBinCommand.CanExecute(null));
        _preview.SetResult(new([]));
        await preview;
        Assert.Null(clean.BlockedReason);
        Assert.Null(space.BlockedReason);
        Assert.True(clean.CleanCommand.CanExecute(null));

        await space.LoadCommand.ExecuteAsync(null);
        await space.ScanCommand.ExecuteAsync(null);
        var go = new TaskCompletionSource();
        fakes.DuringRecycle = go.Task;
        var recycle = space.RecycleCommand.ExecuteAsync(@"C:\root.bin");
        Assert.Equal("Available when the file has been recycled.", clean.BlockedReason);
        Assert.Equal("Available when the file has been recycled.", organize.BlockedReason);
        go.SetResult();
        await recycle;
        Assert.Null(clean.BlockedReason);
    }

    [Fact]
    public async Task Excluded_folders_opens_settings()
    {
        var clean = await Checked();
        var shell = new ShellViewModel(new OverviewViewModel(new FakeDiskInfoProvider(() => new DiskReport([], [], true))),
            new SpaceFakes().Create(), "C:", clean);
        shell.SelectedMainPage = shell.MainPages[2];
        clean.OpenSettingsCommand.Execute(null);
        Assert.Equal("Settings", shell.CurrentPage.Name);
    }

    [Fact]
    public async Task Opens_100000_files_quickly()
    {
        _groups = [Group("user-temp", Enumerable.Range(0, 100_000).Select(i => $"f{i}"))];
        var page = await Checked();
        page.SelectedLine = page.Rows[0];
        var time = Stopwatch.StartNew();
        page.Rows[0].IsOpen = true;
        Assert.True(time.Elapsed < TimeSpan.FromSeconds(1), $"Took {time.Elapsed}");
        Assert.Equal(100_002, page.Lines.Count);
    }

    public Task<IReadOnlyList<CleanupGroup>> AnalyzeAsync(
        IReadOnlyList<string> excluded, IProgress<string> progress, CancellationToken token) =>
        Task.FromResult<IReadOnlyList<CleanupGroup>>(_groups);

    public bool IsRunning(CleanupRule rule) => _browserOpen;
    public IReadOnlyList<string> Load() => _settingsFail ? throw new InvalidDataException("raw detail") : _excluded;
    void IExclusions.Save(IReadOnlyList<string> folders) => _excluded = folders;
    public bool IsRecyclingAvailable => true;

    public Task<SkipReason?> EmptyBinAsync(BinInfo approved, CancellationToken token)
    {
        _actions.Add("bin");
        return Task.FromResult(_binProblem);
    }

    public Task<IReadOnlyList<FileOutcome>> RemoveEmptiedFoldersAsync(
        CleanupFolder folder, IReadOnlyList<string> deletedFiles, CancellationToken token) => Task.FromResult(_folders);

    public Task<IReadOnlyList<FileOutcome>> RecycleAsync(
        IReadOnlyList<PlannedFile> files, CleanupFolder? folder, CancellationToken cancellationToken) => Act("recycle", files, null);

    public Task<IReadOnlyList<FileOutcome>> DeletePermanentlyAsync(
        IReadOnlyList<PlannedFile> files, CleanupFolder folder, CancellationToken cancellationToken) => Act("delete", files, _deleteProblem);

    private Task<IReadOnlyList<FileOutcome>> Act(string action, IReadOnlyList<PlannedFile> files, SkipReason? problem)
    {
        _actions.Add(action);
        _afterBatch?.Invoke();
        return Task.FromResult<IReadOnlyList<FileOutcome>>(_losesResults ? [] : [.. files.Select(f => new FileOutcome(f.Path, problem))]);
    }

    private readonly TaskCompletionSource<OrganizationPlan> _preview = new();
    public string Downloads => @"C:\Downloads";
    public string Desktop => @"C:\Desktop";
    public Task<OrganizationPlan> PreviewAsync(string folder, OrganizeBy by, CancellationToken token) => _preview.Task;
    public Task<MoveRun> MoveAsync(IReadOnlyList<PlannedMove> moves, CancellationToken cancellationToken) => throw new InvalidOperationException();
    public Task<IReadOnlyList<FileOutcome>> UndoAsync(string runId, CancellationToken cancellationToken) => throw new InvalidOperationException();
    public Task<IReadOnlyList<RecoveredMove>> RecoverAsync(CancellationToken cancellationToken) => throw new InvalidOperationException();
}
