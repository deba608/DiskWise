using System.Globalization;
using DiskWise.Core.Operations;
using DiskWise.Windows.Operations;
using DiskWise.Windows.Tests.Scanning;

namespace DiskWise.Windows.Tests.Operations;

public sealed class OrganizeTests : IDisposable
{
    private readonly TestFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    private Task<OrganizationPlan> Preview(OrganizeBy by = OrganizeBy.Type) =>
        new OrganizePlanner(new CleanupFolder(_folder.Path, false)).PreviewAsync(_folder.Path, by, default);

    [Fact]
    public async Task Plans_only_supported_top_level_files_and_a_second_pass_moves_nothing()
    {
        foreach (var extension in new[] { "JPG", "mp4", "ogg", "PDF", "7z", "msix", "lnk", "url", "part", "crdownload", "bin" })
        {
            _folder.File("item." + extension, 10);
        }

        _folder.File("desktop.ini", 10);
        _folder.File("README", 10);
        File.SetAttributes(_folder.File("hidden.pdf", 10), FileAttributes.Hidden);
        _folder.File(@"Documents\item.PDF", 20);
        _folder.File(@"Documents\item (2).PDF", 20);
        _folder.File("item (3).PDF", 10);
        var preview = await Preview();
        var moves = preview.Rows.Select(r => r.Move).OfType<PlannedMove>().ToArray();
        Assert.Equal(7, moves.Length);
        Assert.Equal(7, moves.Select(m => m.Destination).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(["Archives", "Documents", "Images", "Installers", "Music", "Videos"],
            moves.Select(m => Path.GetFileName(Path.GetDirectoryName(m.Destination))).Distinct().Order());
        Assert.False(Directory.Exists(Path.Combine(_folder.Path, "Images")));
        var mover = new FileMover(Path.Combine(_folder.Path, "journal"), new(_folder.Path, false));
        var run = await mover.MoveAsync(moves, default);
        Assert.All(run.Outcomes, o => Assert.True(o.Succeeded));
        Assert.All((await Preview()).Rows, r => Assert.Null(r.Move));
        Assert.Equal(20, new FileInfo(Path.Combine(_folder.Path, "Documents", "item.PDF")).Length);
    }

    [Fact]
    public async Task History_finds_a_run_after_restart_and_stops_offering_undo_after_restore()
    {
        _folder.File("sample.pdf", 32);
        var scope = new CleanupFolder(_folder.Path, false);
        var journals = Path.Combine(_folder.Path, "journal");
        var plan = Assert.Single((await Preview()).Rows).Move!;
        await new FileMover(journals, scope).MoveAsync([plan], default);
        await new RunHistory(_folder.Path).RecordCleanAsync(1, 2, 3);
        var runs = await new RunHistory(_folder.Path).ReadAsync(default);
        Assert.Contains("cannot be undone", runs.Single(r => r.Type == "Clean").Result);
        var move = Assert.Single(runs, r => r.CanUndo);
        Assert.Equal(new RunCounts(1, 0, 0, 0, 0), move.Counts);
        var result = await new FileMover(journals, scope).UndoAsync(move.RunId!, default);
        Assert.True(Assert.Single(result).Succeeded);
        Assert.True(File.Exists(plan.File.Path));
        var after = await new RunHistory(_folder.Path).ReadAsync(default);
        Assert.DoesNotContain(after, r => r.CanUndo);
        Assert.Equal(new RunCounts(1, 0, 0, 1, 0), after.Single(r => r.Type == "Organize").Counts);
    }

    [Fact]
    public async Task History_counts_each_outcome_and_survives_a_damaged_run()
    {
        await new RunHistory(_folder.Path).RecordCleanAsync(5, 2, 1);
        var clean = Assert.Single(await new RunHistory(_folder.Path).ReadAsync(default));
        Assert.Equal(new RunCounts(7, 5, 2, 0, 1), clean.Counts);

        _folder.File(@"history\damaged.json", 0);
        File.WriteAllText(Path.Combine(_folder.Path, "history", "damaged.json"), "{");
        var runs = await new RunHistory(_folder.Path).ReadAsync(default);
        Assert.Equal(2, runs.Count);
        var damaged = Assert.Single(runs, r => r.Counts is null);
        Assert.StartsWith("Could not read this run.", damaged.Result);
    }

    [Fact]
    public async Task An_edit_before_moving_is_counted_even_without_a_rename_record()
    {
        var path = _folder.File("report.pdf", 20);
        var move = Assert.Single((await Preview()).Rows).Move!;
        File.AppendAllText(path, "changed");
        var mover = new FileMover(Path.Combine(_folder.Path, "journal"), new(_folder.Path, false));
        await mover.MoveAsync([move], default);
        var run = Assert.Single(await new RunHistory(_folder.Path).ReadAsync(default));
        Assert.False(run.CanUndo);
        Assert.Contains("Skipped or unconfirmed 1", run.Result);
        Assert.Equal(new RunCounts(0, 0, 0, 0, 1), run.Counts);
    }

    [Fact]
    public async Task Leaves_a_file_that_became_hidden_after_preview()
    {
        var path = _folder.File("photo.jpg", 20);
        var move = Assert.Single((await Preview()).Rows).Move!;
        File.SetAttributes(path, FileAttributes.Hidden);
        var mover = new FileMover(Path.Combine(_folder.Path, "journal"), new(_folder.Path, false));
        var run = await mover.MoveAsync([move], default);
        Assert.Equal(SkipReason.Changed, Assert.Single(run.Outcomes).Problem);
        Assert.True(File.Exists(path));
    }

    [Fact]
    public async Task Sorts_by_month_modified_then_a_second_pass_moves_nothing_and_undo_restores()
    {
        var march = _folder.File("march.pdf", 10);
        var clash = _folder.File("photo.jpg", 10);
        File.SetLastWriteTime(march, new DateTime(2025, 3, 31, 23, 30, 0));
        File.SetLastWriteTime(clash, new DateTime(2024, 12, 1, 0, 30, 0));
        _folder.File(@"2024-12\photo.jpg", 20);
        _folder.File("link.lnk", 10);
        _folder.File("unknown.bin", 10);

        var rows = (await Preview(OrganizeBy.Month)).Rows;
        var moves = rows.Select(r => r.Move).OfType<PlannedMove>().ToArray();
        Assert.Equal([@"2024-12\photo (2).jpg", @"2025-03\march.pdf"],
            moves.Select(m => Path.GetRelativePath(_folder.Path, m.Destination)).Order());
        Assert.False(Directory.Exists(Path.Combine(_folder.Path, "2025-03")));

        var mover = new FileMover(Path.Combine(_folder.Path, "journal"), new(_folder.Path, false));
        var run = await mover.MoveAsync(moves, default);
        Assert.All(run.Outcomes, o => Assert.True(o.Succeeded));
        Assert.All((await Preview(OrganizeBy.Month)).Rows, r => Assert.Null(r.Move));
        Assert.All(await mover.UndoAsync(run.Id, default), o => Assert.True(o.Succeeded));
        Assert.True(File.Exists(march));
        Assert.Equal(20, new FileInfo(Path.Combine(_folder.Path, "2024-12", "photo.jpg")).Length);
    }

    [Fact]
    public async Task Leaves_a_file_without_a_usable_date_and_uses_the_same_month_names_everywhere()
    {
        File.SetLastWriteTime(_folder.File("old.pdf", 10), new DateTime(1975, 1, 1));
        File.SetLastWriteTime(_folder.File("new.pdf", 10), new DateTime(2025, 3, 5));
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("th-TH");
            var rows = (await Preview(OrganizeBy.Month)).Rows;
            Assert.EndsWith(@"2025-03\new.pdf", rows.Single(r => r.Name == "new.pdf").Move!.Destination);
            Assert.Equal("No usable date", rows.Single(r => r.Name == "old.pdf").Note);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Theory]
    [InlineData(OrganizeBy.Type, "Documents")]
    [InlineData(OrganizeBy.Month, "2025-03")]
    public async Task Refuses_a_linked_destination(OrganizeBy by, string folder)
    {
        File.SetLastWriteTime(_folder.File("a.txt", 1), new DateTime(2025, 3, 5));
        _folder.File(@"real\b.txt", 1);
        TestFolder.Run("cmd", "/c", "mklink", "/J", Path.Combine(_folder.Path, folder), Path.Combine(_folder.Path, "real"));
        Assert.All((await Preview(by)).Rows, r => Assert.Null(r.Move));
    }
}
