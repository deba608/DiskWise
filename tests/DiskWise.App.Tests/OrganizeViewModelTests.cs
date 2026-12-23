using DiskWise.App.ViewModels;
using DiskWise.Core.Operations;

namespace DiskWise.App.Tests;

public sealed class OrganizeViewModelTests : IOrganizePlanner, IFileMover, IRunHistory
{
    public string Downloads => @"C:\Downloads";
    public string Desktop => @"C:\Desktop";

    public Task<OrganizationPlan> PreviewAsync(string folder, OrganizeBy by, CancellationToken token)
    {
        _by = by;
        return Task.FromResult(new OrganizationPlan([
            new("report.pdf", new(new(folder + @"\report.pdf", SpaceFakes.Identity),
                folder + @"\Documents\report (2).pdf"), "Name exists"),
            new("holiday.jpg", new(new(folder + @"\holiday.jpg", SpaceFakes.Identity),
                folder + @"\Images\holiday.jpg"), ""),
            new("setup.part", null, "Unfinished download"),
        ]));
    }

    private OrganizeBy? _by;

    [Fact]
    public async Task Changing_the_sort_clears_the_preview_and_is_used_by_the_next_one()
    {
        var page = new OrganizeViewModel(this, () => null, this, _ => false);
        await page.PreviewCommand.ExecuteAsync(null);
        Assert.Equal(OrganizeBy.Type, _by);
        page.SortBy = "Month modified";
        Assert.Empty(page.Rows);
        Assert.False(page.CanMove);
        await page.PreviewCommand.ExecuteAsync(null);
        Assert.Equal(OrganizeBy.Month, _by);
    }

    [Fact]
    public async Task Allows_unticking_and_invalidates_preview_on_folder_change()
    {
        var page = new OrganizeViewModel(this, () => null, this, _ => false);
        await page.PreviewCommand.ExecuteAsync(null);
        Assert.Equal(2, page.SelectedCount);
        Assert.Equal(@"Documents\report (2).pdf", page.Rows[0].Destination);
        Assert.False(page.Rows[2].Available);
        page.Rows[0].Selected = false;
        Assert.Equal(1, page.SelectedCount);
        page.ChooseCommand.Execute("Desktop");
        Assert.Empty(page.Rows);
        Assert.Equal(Desktop, page.Folder);
    }

    private readonly List<PlannedMove> _moves = [];

    Task IRunHistory.RecordCleanAsync(long deleted, long recycled, long skipped) => Task.CompletedTask;

    public Task<IReadOnlyList<PastRun>> ReadAsync(CancellationToken token) =>
        Task.FromResult<IReadOnlyList<PastRun>>([
            new(DateTime.Now, "Clean", "Deleted 2"),
            new(DateTime.Now, "Organize", "Moved 1", "run", Downloads),
        ]);

    [Fact]
    public async Task Only_an_outstanding_move_can_request_undo_from_history()
    {
        var history = new HistoryViewModel(this, this);
        PastRun? requested = null;
        history.UndoRequested += run => requested = run;
        await history.RefreshCommand.ExecuteAsync(null);
        history.UndoCommand.Execute(history.Runs[0].Run);
        Assert.Null(requested);
        history.UndoCommand.Execute(history.Runs[1].Run);
        Assert.Equal("run", requested?.RunId);
    }

    public Task<MoveRun> MoveAsync(IReadOnlyList<PlannedMove> moves, CancellationToken cancellationToken)
    {
        _moves.AddRange(moves);
        return Task.FromResult(new MoveRun("run", moves.Select(m => new FileOutcome(m.File.Path, null)).ToArray()));
    }

    public Task<IReadOnlyList<FileOutcome>> UndoAsync(string runId, CancellationToken cancellationToken)
    {
        Assert.Equal("run", runId);
        return Task.FromResult<IReadOnlyList<FileOutcome>>([new(_moves.Single().Destination, SkipReason.Changed)]);
    }

    public Task<IReadOnlyList<RecoveredMove>> RecoverAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<RecoveredMove>>([]);

    [Fact]
    public async Task Only_confirmed_checked_files_move_and_failed_undo_can_be_retried()
    {
        var approve = false;
        var page = new OrganizeViewModel(this, () => null, this, _ => approve);
        await page.PreviewCommand.ExecuteAsync(null);
        page.Rows[0].Selected = false;
        await page.MoveCommand.ExecuteAsync(null);
        Assert.Empty(_moves);
        approve = true;
        await page.MoveCommand.ExecuteAsync(null);
        Assert.EndsWith("holiday.jpg", Assert.Single(_moves).File.Path);
        Assert.False(page.CanMove);
        Assert.True(page.CanUndo);
        await page.UndoCommand.ExecuteAsync(null);
        Assert.Contains("changed", Assert.Single(page.Rows).Note);
        Assert.True(page.CanUndo);
    }
}
