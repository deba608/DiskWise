using DiskWise.App.ViewModels;
using DiskWise.Core.Cleanup;
using DiskWise.Core.Operations;

namespace DiskWise.App.Tests;

public sealed class CleanTests : ICleanupAnalyzer, IExclusions, IFileRemover
{
    private readonly List<string> _actions = [];
    private IReadOnlyList<string> _excluded = [];
    private Confirmation? _question;
    private bool _accept;

    private CleanViewModel Page() => new(this, this, this, () => @"C:\Sample", question =>
    {
        _question = question;
        return _accept;
    });

    [Fact]
    public async Task Reviews_exact_paths_and_cancel_leaves_the_plan_intact()
    {
        var page = Page();
        await page.CheckCommand.ExecuteAsync(null);
        Assert.True(page.Rows[0].Selected);
        Assert.False(page.Rows[1].Selected);
        page.ViewCommand.Execute(page.Rows[0]);
        Assert.Equal(@"C:\Sample\file.tmp", Assert.Single(page.Detail!.Group.Items).Path);
        await page.CleanCommand.ExecuteAsync(null);
        Assert.Contains("cannot be undone", _question!.Details);
        Assert.Empty(_actions);
        Assert.True(page.Rows[0].Selected);
    }

    [Fact]
    public async Task Mixed_confirmation_and_results_distinguish_actions_and_skips()
    {
        var page = Page();
        await page.CheckCommand.ExecuteAsync(null);
        page.Rows[1].Selected = true;
        _accept = true;
        await page.CleanCommand.ExecuteAsync(null);
        Assert.Contains("Permanently delete 1", _question!.Details);
        Assert.Contains("Move 1", _question.Details);
        Assert.Equal(["delete", "recycle"], _actions);
        Assert.Contains(page.Results, r => r.Contains("changed", StringComparison.Ordinal));
        Assert.Contains("Recycled 1", page.Status);
        Assert.Empty(page.Rows);
    }

    [Fact]
    public async Task Bin_requires_its_own_confirmation()
    {
        var page = Page();
        await page.CheckCommand.ExecuteAsync(null);
        page.Rows[2].Selected = true;
        Assert.False(page.CleanCommand.CanExecute(null));
        page.Rows[0].Selected = false;
        await page.CleanCommand.ExecuteAsync(null);
        Assert.Contains("entire bin", _question!.Details);
        Assert.Empty(_actions);
        _accept = true;
        await page.CleanCommand.ExecuteAsync(null);
        Assert.Equal(["bin"], _actions);
    }

    [Fact]
    public async Task Changing_exclusions_invalidates_the_preview()
    {
        var page = Page();
        await page.CheckCommand.ExecuteAsync(null);
        page.AddCommand.Execute(null);
        Assert.Empty(page.Rows);
        Assert.False(page.CleanCommand.CanExecute(null));
        Assert.Equal(@"C:\Sample", Assert.Single(_excluded));
        page.RemoveCommand.Execute(_excluded[0]);
        Assert.Empty(_excluded);
    }

    public Task<IReadOnlyList<CleanupGroup>> AnalyzeAsync(
        IReadOnlyList<string> excluded, IProgress<string> progress, CancellationToken token)
    {
        var rules = CleanupRuleValidator.LoadBuiltIn().ToDictionary(r => r.Id);
        return Task.FromResult<IReadOnlyList<CleanupGroup>>([
            new(rules["user-temp"], [new(new(@"C:\Sample\file.tmp", SpaceFakes.Identity), null)], null),
            new(rules["old-installers"], [new(new(@"C:\Downloads\file.exe", SpaceFakes.Identity), null)], null),
            new(rules["recycle-bin"], [], null, new(4, 50)),
        ]);
    }

    public bool IsRunning(CleanupRule rule) => false;
    public IReadOnlyList<string> Load() => _excluded;
    void IExclusions.Save(IReadOnlyList<string> folders) => _excluded = folders;
    public bool IsRecyclingAvailable => true;

    public Task<SkipReason?> EmptyBinAsync(BinInfo approved, CancellationToken token)
    {
        _actions.Add("bin");
        return Task.FromResult<SkipReason?>(null);
    }

    public Task<IReadOnlyList<FileOutcome>> RecycleAsync(
        IReadOnlyList<PlannedFile> files, CleanupFolder? folder, CancellationToken cancellationToken)
    {
        _actions.Add("recycle");
        return Task.FromResult<IReadOnlyList<FileOutcome>>([new(files[0].Path, null)]);
    }

    public Task<IReadOnlyList<FileOutcome>> DeletePermanentlyAsync(
        IReadOnlyList<PlannedFile> files, CleanupFolder folder, CancellationToken cancellationToken)
    {
        _actions.Add("delete");
        return Task.FromResult<IReadOnlyList<FileOutcome>>([new(files[0].Path, SkipReason.Changed)]);
    }
}
