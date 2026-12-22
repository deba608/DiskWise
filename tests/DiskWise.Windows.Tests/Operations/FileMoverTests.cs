using DiskWise.Core.Operations;
using DiskWise.Windows.Operations;
using DiskWise.Windows.Tests.Scanning;

namespace DiskWise.Windows.Tests.Operations;

public sealed class FileMoverTests : IDisposable
{
    private readonly TestFolder _folder = new();
    private readonly CleanupFolder _allowed;
    private readonly FileMover _mover;

    public FileMoverTests()
    {
        _allowed = new(_folder.Path, false);
        _mover = new(Journals, _allowed);
    }

    private string Journals => $@"{_folder.Path}\journal";

    public void Dispose() => _folder.Dispose();

    private string At(string relativePath) => $@"\\?\{_folder.Path}\{relativePath}";

    private async Task<PlannedMove> Plan(string from, string to) => new(
        (await new FileChecker().CheckAsync([At(from)], _allowed, default)).Single().Plan!, At(to));

    /// <summary>Leaves a journal with a planned move from a.txt to b.txt, and no result.</summary>
    private async Task WriteUnfinishedMove()
    {
        var plan = await Plan("a.txt", "b.txt");
        using var journal = MoveJournal.Create(Journals, "run");
        journal.AddPlanned(1, $@"{_folder.Path}\a.txt", $@"{_folder.Path}\b.txt", plan.File.Identity, null);
    }

    private static SkipReason?[] Problems(IEnumerable<FileOutcome> outcomes) => [.. outcomes.Select(o => o.Problem)];

    [Fact]
    public async Task Moves_a_file_into_a_new_folder_and_back_again()
    {
        var content = File.ReadAllBytes(_folder.File("a.txt", 100));
        var time = File.GetLastWriteTimeUtc(At("a.txt"));

        var run = await _mover.MoveAsync([await Plan("a.txt", @"Documents\a.txt")], default);

        Assert.Equal([null], Problems(run.Outcomes));
        Assert.False(File.Exists(At("a.txt")));
        Assert.Equal(content, File.ReadAllBytes(At(@"Documents\a.txt")));

        // A new mover stands for the app being closed and opened again.
        Assert.Equal([null], Problems(await new FileMover(Journals, _allowed).UndoAsync(run.Id, default)));
        Assert.Equal(content, File.ReadAllBytes(At("a.txt")));
        Assert.Equal(time, File.GetLastWriteTimeUtc(At("a.txt")));
        Assert.False(File.Exists(At(@"Documents\a.txt")));

        // Everything is already back, so there is nothing left to undo.
        Assert.Empty(await _mover.UndoAsync(run.Id, default));
    }

    [Fact]
    public async Task Moves_only_the_chosen_file_when_a_neighbour_differs_by_a_dot()
    {
        _folder.File("a.", 10);
        _folder.File("a", 20);

        var run = await _mover.MoveAsync([await Plan("a.", "b.")], default);

        Assert.Equal([null], Problems(run.Outcomes));
        Assert.Equal(20, new FileInfo(At("a")).Length);
        Assert.Equal(10, new FileInfo(At("b.")).Length);
        Assert.False(File.Exists(At("b")));
    }

    [Fact]
    public async Task Never_overwrites_a_file_that_appeared_after_the_preview()
    {
        _folder.File("a.txt", 10);
        var plan = await Plan("a.txt", @"Documents\a.txt");
        _folder.File(@"Documents\a.txt", 20);

        Assert.Equal([SkipReason.DestinationExists], Problems((await _mover.MoveAsync([plan], default)).Outcomes));
        Assert.Equal(10, new FileInfo(At("a.txt")).Length);
        Assert.Equal(20, new FileInfo(At(@"Documents\a.txt")).Length);
    }

    [Fact]
    public async Task Never_overwrites_even_when_the_file_appears_at_the_last_moment()
    {
        _folder.File("a.txt", 10);
        var plan = await Plan("a.txt", @"Documents\a.txt");
        var journal = new FakeJournal { OnPlanned = () => _folder.File(@"Documents\a.txt", 20) };

        Assert.Equal([SkipReason.DestinationExists], Problems((await Mover(journal).MoveAsync([plan], default)).Outcomes));
        Assert.Equal(20, new FileInfo(At(@"Documents\a.txt")).Length);
        Assert.True(File.Exists(At("a.txt")));
    }

    [Fact]
    public async Task Folders_cannot_be_swapped_between_the_check_and_the_move()
    {
        _folder.File(@"from\a.txt", 10);
        _folder.File(@"to\other.txt", 10);
        var plan = await Plan(@"from\a.txt", @"to\a.txt");
        var swapped = 0;
        var journal = new FakeJournal
        {
            OnPlanned = () =>
            {
                foreach (var name in new[] { "from", "to" })
                {
                    try
                    {
                        Directory.Move(At(name), At(name + "2"));
                        swapped++;
                    }
                    catch (IOException)
                    {
                        // Expected, because the folder is held.
                    }
                }
            },
        };

        Assert.Equal([null], Problems((await Mover(journal).MoveAsync([plan], default)).Outcomes));
        Assert.Equal(0, swapped);
    }

    [Fact]
    public async Task Leaves_an_edited_file_where_it_is()
    {
        _folder.File("a.txt", 10);
        var plan = await Plan("a.txt", "b.txt");
        File.AppendAllText(At("a.txt"), "new work");

        Assert.Equal([SkipReason.Changed], Problems((await _mover.MoveAsync([plan], default)).Outcomes));
        Assert.True(File.Exists(At("a.txt")));
    }

    [Fact]
    public async Task Leaves_a_file_in_use_where_it_is()
    {
        _folder.File("a.txt", 10);
        var plan = await Plan("a.txt", "b.txt");
        using (new FileStream(At("a.txt"), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.Equal([SkipReason.InUse], Problems((await _mover.MoveAsync([plan], default)).Outcomes));
        }

        Assert.True(File.Exists(At("a.txt")));
    }

    [Theory]
    [InlineData(@"repo\a.txt", SkipReason.Protected)]
    [InlineData(@"repo\new\a.txt", SkipReason.Protected)]
    [InlineData(@".ssh\a.txt", SkipReason.Protected)]
    [InlineData(@"link\a.txt", SkipReason.Link)]
    [InlineData(@"x\..\a.txt", SkipReason.UnsafePath)]
    [InlineData(@"one\two\a.txt", SkipReason.Missing)]
    public async Task Refuses_unsafe_destinations(string destination, SkipReason expected)
    {
        _folder.File("a.txt", 10);
        _folder.File(@"repo\.git\config", 10);
        _folder.File(@"real\b.txt", 10);
        TestFolder.Run("cmd", "/c", "mklink", "/J", $@"{_folder.Path}\link", $@"{_folder.Path}\real");

        var run = await _mover.MoveAsync([await Plan("a.txt", destination)], default);

        Assert.Equal([expected], Problems(run.Outcomes));
        Assert.True(File.Exists(At("a.txt")));
        Assert.False(Directory.Exists(At(@"repo\new")));
    }

    [Fact]
    public async Task Moves_nothing_when_the_journal_cannot_be_created()
    {
        _folder.File("a.txt", 10);
        File.WriteAllText(Journals, "a file where the folder should be");

        var run = await _mover.MoveAsync([await Plan("a.txt", "b.txt")], default);

        Assert.Equal([SkipReason.JournalFailed], Problems(run.Outcomes));
        Assert.True(File.Exists(At("a.txt")));
    }

    [Fact]
    public async Task Writes_the_plan_before_moving_and_moves_nothing_when_that_fails()
    {
        _folder.File("a.txt", 10);
        var wasStillThere = false;
        var journal = new FakeJournal
        {
            OnPlanned = () =>
            {
                wasStillThere = File.Exists(At("a.txt"));
                throw new IOException("The disk is full.");
            },
        };

        var run = await Mover(journal).MoveAsync([await Plan("a.txt", "b.txt")], default);

        Assert.Equal([SkipReason.JournalFailed], Problems(run.Outcomes));
        Assert.True(wasStillThere);
        Assert.True(File.Exists(At("a.txt")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Works_out_what_happened_when_the_app_stopped_in_the_middle(bool stoppedAfterMoving)
    {
        _folder.File("a.txt", 10);
        await WriteUnfinishedMove();

        // An interrupted write leaves half a line at the end.
        File.AppendAllText($@"{Journals}\run.jsonl", "{\"Ty");
        if (stoppedAfterMoving)
        {
            File.Move(At("a.txt"), At("b.txt"));
        }

        Assert.Equal(stoppedAfterMoving, Assert.Single(await _mover.RecoverAsync(default)).WasMoved);
        Assert.Empty(await _mover.RecoverAsync(default));
        Assert.Equal(stoppedAfterMoving ? [null] : [], Problems(await _mover.UndoAsync("run", default)));
        Assert.True(File.Exists(At("a.txt")));
        Assert.False(File.Exists(At("b.txt")));
    }

    [Fact]
    public async Task Says_so_when_an_interrupted_file_is_at_neither_path()
    {
        _folder.File("a.txt", 10);
        await WriteUnfinishedMove();
        File.Move(At("a.txt"), At("elsewhere.txt"));

        Assert.Null(Assert.Single(await _mover.RecoverAsync(default)).WasMoved);
        Assert.Empty(await _mover.UndoAsync("run", default));
    }

    [Fact]
    public async Task Undo_also_works_out_an_interrupted_move()
    {
        _folder.File("a.txt", 10);
        await WriteUnfinishedMove();
        File.Move(At("a.txt"), At("b.txt"));

        Assert.Equal([null], Problems(await _mover.UndoAsync("run", default)));
        Assert.True(File.Exists(At("a.txt")));
    }

    [Fact]
    public async Task Undo_leaves_an_edited_file_where_it_is()
    {
        _folder.File("a.txt", 10);
        var run = await _mover.MoveAsync([await Plan("a.txt", "b.txt")], default);
        File.AppendAllText(At("b.txt"), "new work");

        Assert.Equal([SkipReason.Changed], Problems(await _mover.UndoAsync(run.Id, default)));
        Assert.True(File.Exists(At("b.txt")));
    }

    [Fact]
    public async Task Undo_leaves_the_file_when_its_old_path_is_taken()
    {
        _folder.File("a.txt", 10);
        var run = await _mover.MoveAsync([await Plan("a.txt", "b.txt")], default);
        _folder.File("a.txt", 20);

        Assert.Equal([SkipReason.DestinationExists], Problems(await _mover.UndoAsync(run.Id, default)));
        Assert.Equal(20, new FileInfo(At("a.txt")).Length);
        Assert.Equal(10, new FileInfo(At("b.txt")).Length);
    }

    [Fact]
    public async Task Undo_goes_backwards_so_files_that_took_a_freed_name_come_back()
    {
        _folder.File("a.txt", 10);
        _folder.File("b.txt", 20);
        var run = await _mover.MoveAsync([await Plan("a.txt", "c.txt"), await Plan("b.txt", "a.txt")], default);
        Assert.Equal([null, null], Problems(run.Outcomes));

        Assert.Equal([null, null], Problems(await _mover.UndoAsync(run.Id, default)));
        Assert.Equal(10, new FileInfo(At("a.txt")).Length);
        Assert.Equal(20, new FileInfo(At("b.txt")).Length);
    }

    [Fact]
    public async Task Undo_of_an_unknown_run_does_nothing()
    {
        Assert.Empty(await _mover.UndoAsync("none", default));
        Assert.Empty(await _mover.UndoAsync(@"..\none", default));
    }

    [Fact]
    public async Task A_journal_in_use_by_a_running_app_is_not_recovered()
    {
        using var journal = MoveJournal.Create(Journals, "run");
        journal.AddPlanned(1, $@"{_folder.Path}\a.txt", $@"{_folder.Path}\b.txt", default, null);

        Assert.Empty(await _mover.RecoverAsync(default));
    }

    [Fact]
    public async Task Cancelling_stops_before_the_next_file()
    {
        _folder.File("a.txt", 10);
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();

        Assert.Empty((await _mover.MoveAsync([await Plan("a.txt", "b.txt")], cancel.Token)).Outcomes);
        Assert.True(File.Exists(At("a.txt")));
    }

    private FileMover Mover(IMoveJournal journal) => new(Journals, _allowed, (_, _) => journal);

    private sealed class FakeJournal : IMoveJournal
    {
        public Action OnPlanned { get; init; } = () => { };

        public void AddPlanned(int id, string from, string to, FileIdentity identity, int? undoes) => OnPlanned();

        public void AddResult(int id, bool? wasMoved)
        {
        }

        public void Dispose()
        {
        }
    }
}
