using System.IO;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Data;
using DiskWise.App.Controls;
using DiskWise.App.ViewModels;
using DiskWise.Core.Operations;

namespace DiskWise.App.Tests;

[Collection(nameof(Screen))]
public sealed class OrganizeGroupTests : IOrganizePlanner, IFileMover
{
    private const string Root = @"C:\Sample";
    private readonly List<PlannedMove> _moved = [];
    private readonly List<OrganizeRow> _plan = [];
    private bool _accept = true;
    private int _reached = int.MaxValue;
    private Action _duringMove = () => { };
    private Func<PlannedMove, SkipReason?> _problem = _ => null;
    private IReadOnlyList<FileOutcome> _undone = [];

    public string Downloads => Root;
    public string Desktop => @"C:\Desktop";

    public Task<OrganizationPlan> PreviewAsync(string folder, OrganizeBy by, CancellationToken token) =>
        Task.FromResult(new OrganizationPlan(_plan));

    public Task<MoveRun> MoveAsync(IReadOnlyList<PlannedMove> moves, CancellationToken cancellationToken)
    {
        _moved.AddRange(moves);
        _duringMove();
        return Task.FromResult(new MoveRun("run",
            [.. moves.Take(_reached).Select(m => new FileOutcome(m.File.Path, _problem(m)))]));
    }

    public Task<IReadOnlyList<FileOutcome>> UndoAsync(string runId, CancellationToken cancellationToken) => Task.FromResult(_undone);

    public Task<IReadOnlyList<RecoveredMove>> RecoverAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<RecoveredMove>>([]);

    private void Moves(string folder, int count, string extension) => _plan.AddRange(
        Enumerable.Range(1, count).Select(i => Move($"file{i:00}{extension}", folder, $"file{i:00}{extension}")));

    private static OrganizeRow Move(string name, string folder, string newName) =>
        new(name, new(new(Path.Combine(Root, name), SpaceFakes.Identity), Path.Combine(Root, folder, newName)), "");

    private async Task<OrganizeViewModel> Previewed()
    {
        var page = new OrganizeViewModel(this, () => null, this, _ => _accept);
        await page.PreviewCommand.ExecuteAsync(null);
        return page;
    }

    private static MoveGroup Group(OrganizeViewModel page, string folder) =>
        page.Lines.OfType<MoveGroup>().Single(g => g.Folder == folder);

    [Fact]
    public async Task Groups_by_destination_folder()
    {
        Moves("Images", 21, ".jpg");
        Moves("Documents", 31, ".pdf");
        var page = await Previewed();
        Assert.Equal(["Documents", "Images"], page.Lines.Cast<MoveGroup>().Select(g => g.Folder));
        Assert.All(page.Lines.Cast<MoveGroup>(), g => Assert.False(g.IsOpen));
        Assert.Equal("31 files", Group(page, "Documents").Count);
        Assert.Equal("Documents, ticked, closed, 31 files", Group(page, "Documents").Spoken);

        var images = Group(page, "Images");
        page.SelectedLine = images;
        images.IsOpen = true;
        Assert.Equal(23, page.Lines.Count);
        Assert.Same(images.Files[0], page.Lines[2]);
        Assert.Same(images, page.SelectedLine);
        page.SelectedLine = images.Files[3];
        images.IsOpen = false;
        Assert.Equal(2, page.Lines.Count);
        Assert.Same(images, page.SelectedLine);
    }

    [Fact]
    public async Task Unticking_one_file_makes_the_group_partial()
    {
        Moves("Images", 21, ".jpg");
        var page = await Previewed();
        var group = Group(page, "Images");
        Assert.True(group.Selected);
        group.Files[4].Toggle();
        Assert.Null(group.Selected);
        Assert.Equal("21 files, 20 selected", group.Count);
        Assert.Contains("partly ticked", group.Spoken);
        Assert.Contains("not ticked", group.Files[4].Spoken);
        Assert.Equal(20, page.SelectedCount);
    }

    [Fact]
    public async Task Ticking_a_partial_group_selects_all()
    {
        Moves("Images", 21, ".jpg");
        var page = await Previewed();
        var group = Group(page, "Images");
        group.Files[0].Selected = false;
        var updates = 0;
        page.PropertyChanged += (_, e) => updates += e.PropertyName == nameof(page.Summary) ? 1 : 0;
        group.Toggle();
        Assert.True(group.Selected);
        Assert.All(group.Files, f => Assert.True(f.Selected));
        group.Toggle();
        Assert.False(group.Selected);
        Assert.All(group.Files, f => Assert.False(f.Selected));
        Assert.Equal("21 files, 0 selected", group.Count);
        Assert.Equal(2, updates);
        Assert.False(page.MoveCommand.CanExecute(null));
        Assert.Equal("Nothing selected.", page.Summary);
    }

    [Fact]
    public async Task Only_ticked_files_move()
    {
        Moves("Documents", 2, ".pdf");
        Moves("Images", 2, ".jpg");
        var page = await Previewed();
        Group(page, "Documents").IsOpen = true;
        Group(page, "Documents").Files[0].Selected = false;
        Group(page, "Images").Files[1].Selected = false;
        await page.MoveCommand.ExecuteAsync(null);
        Assert.Equal(["file02.pdf", "file01.jpg"], _moved.Select(m => Path.GetFileName(m.File.Path)));
    }

    [Fact]
    public async Task Files_that_stay_fold_into_one_line()
    {
        Moves("Images", 1, ".jpg");
        _plan.Add(new("setup.part", null, "Unfinished download"));
        var page = await Previewed();
        var fold = Assert.IsType<StayFold>(page.Lines[^1]);
        Assert.Equal("1 file stays where it is.", fold.Text);
        fold.IsOpen = true;
        var line = Assert.IsType<StayLine>(page.Lines[^1]);
        Assert.Equal("setup.part. Unfinished download", line.Spoken);

        _plan.Add(new("locked.pdf", null, "", SkipReason.InUse));
        Assert.Equal("2 files stay where they are.", ((StayFold)(await Previewed()).Lines[^1]).Text);
        _plan.Add(new("Trips", null, "Folder"));
        page = await Previewed();
        fold = (StayFold)page.Lines[^1];
        Assert.Equal("2 files and 1 folder stay where they are.", fold.Text);
        fold.IsOpen = true;
        Assert.Contains(page.Lines.OfType<StayLine>(), l => l.Reason.StartsWith("Another program is using it."));
    }

    [Fact]
    public async Task New_names_are_shown()
    {
        _plan.Add(Move("report.pdf", "Documents", "report (2).pdf"));
        _plan.Add(Move("notes.pdf", "Documents", "notes.pdf"));
        var files = Group(await Previewed(), "Documents").Files;
        Assert.Equal("Becomes report (2).pdf", files[0].NewName);
        Assert.Equal("report.pdf, ticked. Becomes report (2).pdf", files[0].Spoken);
        Assert.Null(files[1].NewName);
    }

    [Fact]
    public async Task Bar_text()
    {
        Moves("Documents", 31, ".pdf");
        Moves("Images", 21, ".jpg");
        var page = await Previewed();
        Group(page, "Images").Files[0].Selected = false;
        Assert.Equal("51 files will move. You can undo this later.", page.Summary);
        Group(page, "Documents").Toggle();
        Group(page, "Images").Toggle();
        Group(page, "Images").Toggle();
        Group(page, "Images").Files[0].Selected = true;
        Assert.Equal("1 file will move. You can undo this later.", page.Summary);
    }

    [Fact]
    public async Task Preview_is_the_main_action_until_files_can_move()
    {
        var page = new OrganizeViewModel(this, () => null, this, _ => _accept);
        Assert.Equal("Organize Sample", page.Title);
        Assert.True(page.PreviewIsMain);
        Assert.True(page.ShowIntro);
        Assert.Equal("Preview", page.PreviewText);

        _plan.Add(new("setup.part", null, "Unfinished download"));
        await page.PreviewCommand.ExecuteAsync(null);
        Assert.False(page.HasPreview);
        Assert.True(page.PreviewIsMain);
        Assert.Equal("Preview again", page.PreviewText);
        Assert.Equal("No files to move.", page.Status);
        Assert.True(page.ShowStatus);
        Assert.True(page.ShowList);

        Moves("Images", 1, ".jpg");
        await page.PreviewCommand.ExecuteAsync(null);
        Assert.True(page.HasPreview);
        Assert.False(page.PreviewIsMain);

        page.SortBy = "Month modified";
        Assert.False(page.HasPreview);
        Assert.Empty(page.Lines);
        Assert.True(page.PreviewIsMain);
        Assert.True(page.ShowIntro);
    }

    [Fact]
    public async Task Changing_the_order_after_a_run_keeps_its_results()
    {
        Moves("Images", 2, ".jpg");
        var page = await Previewed();
        await page.MoveCommand.ExecuteAsync(null);
        page.SortBy = "Month modified";
        Assert.Contains(page.Lines, l => l is ResultLine);
        Assert.StartsWith("Moved 2", page.Status);
        Assert.True(page.ShowUndo);
    }

    [Fact]
    public async Task Cancelling_the_question_keeps_the_choices()
    {
        Moves("Images", 3, ".jpg");
        var page = await Previewed();
        var group = Group(page, "Images");
        group.IsOpen = true;
        group.Files[0].Selected = false;
        _accept = false;
        await page.MoveCommand.ExecuteAsync(null);
        Assert.Empty(_moved);
        Assert.True(page.HasPreview);
        Assert.Equal(4, page.Lines.Count);
        Assert.Equal(2, page.SelectedCount);
    }

    [Fact]
    public async Task Results_replace_the_groups_and_say_why_files_stayed()
    {
        Moves("Images", 5, ".jpg");
        _problem = m => m.File.Path.EndsWith("file02.jpg", StringComparison.Ordinal) ? SkipReason.InUse
            : m.File.Path.EndsWith("file03.jpg", StringComparison.Ordinal) ? SkipReason.Unconfirmed : null;
        var page = await Previewed();
        await page.MoveCommand.ExecuteAsync(null);
        Assert.Equal(["Moved 3 files", "1 skipped: Another program is using it. Close that program and try again.",
            "1 not confirmed: Windows did not confirm the result. Check these files."],
            page.Lines.Cast<ResultLine>().Select(l => l.Text));
        ((ResultLine)page.Lines[0]).IsOpen = true;
        Assert.Equal(@"C:\Sample\Images\file01.jpg", ((PathLine)page.Lines[1]).Path);
        Assert.False(page.HasPreview);
        Assert.True(page.ShowUndo);
        Assert.True(page.UndoCommand.CanExecute(null));
        Assert.True(page.PreviewIsMain);
    }

    [Fact]
    public async Task Stopping_a_move_names_the_files_it_never_reached()
    {
        Moves("Images", 5, ".jpg");
        _reached = 2;
        var page = await Previewed();
        _duringMove = () => page.CancelCommand.Execute(null);
        await page.MoveCommand.ExecuteAsync(null);
        Assert.Equal(["Moved 2 files", "3 not moved: You stopped before these files."],
            page.Lines.Cast<ResultLine>().Select(l => l.Text));
        Assert.StartsWith("Stopped. Moved 2", page.Status);

        // Without a cancel, a missing outcome is unknown, so it is never reported as untouched.
        _duringMove = () => { };
        page = await Previewed();
        await page.MoveCommand.ExecuteAsync(null);
        Assert.Equal("3 not confirmed: Windows did not confirm the result. Check these files.", ((ResultLine)page.Lines[1]).Text);
    }

    [Fact]
    public async Task Undo_lists_what_was_put_back_and_what_was_not()
    {
        Moves("Images", 2, ".jpg");
        var page = await Previewed();
        await page.MoveCommand.ExecuteAsync(null);
        _undone = [new(@"C:\Sample\Images\file02.jpg", null), new(@"C:\Sample\Images\file01.jpg", SkipReason.DestinationExists)];
        await page.UndoCommand.ExecuteAsync(null);
        Assert.Equal(["Restored 1 file from here", "1 skipped: A file with that name is already there."],
            page.Lines.Cast<ResultLine>().Select(l => l.Text));
        Assert.True(page.ShowUndo);
        _undone = [new(@"C:\Sample\Images\file01.jpg", null)];
        await page.UndoCommand.ExecuteAsync(null);
        Assert.False(page.ShowUndo);
        Assert.False(page.UndoCommand.CanExecute(null));
    }

    [Fact]
    public async Task Says_what_blocks_moving()
    {
        Moves("Images", 1, ".jpg");
        string? task = "cleaning finishes";
        var page = await Previewed();
        page.BlockedBy = () => task;
        Assert.Equal("Available when cleaning finishes.", page.BlockedReason);
        Assert.False(page.MoveCommand.CanExecute(null));
        task = null;
        Assert.Null(page.BlockedReason);
        Assert.True(page.MoveCommand.CanExecute(null));
    }

    [Fact]
    public async Task Tick_box_of_a_partial_group_selects_all()
    {
        Moves("Images", 3, ".jpg");
        var group = Group(await Previewed(), "Images");
        group.Files[0].Selected = false;
        await Screen.OnScreen((window, page) =>
        {
            var box = new TickBox { DataContext = group };
            box.SetBinding(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,
                new Binding(nameof(MoveGroup.Selected)) { Mode = BindingMode.OneWay });
            page.Children.Add(box);
            Screen.Settle(window);
            Assert.Null(box.IsChecked);

            // The same path as a screen reader. A normal box would clear the group here.
            var toggle = (IToggleProvider)new CheckBoxAutomationPeer(box).GetPattern(PatternInterface.Toggle);
            toggle.Toggle();
            Assert.True(group.Selected);
            Assert.True(box.IsChecked);
            toggle.Toggle();
            Assert.False(group.Selected);
            Assert.False(box.IsChecked);
            group.Files[0].Selected = true;
            Assert.Null(box.IsChecked);
        });
    }
}
