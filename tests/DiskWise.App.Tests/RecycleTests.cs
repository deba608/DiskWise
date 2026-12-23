using System.Globalization;
using DiskWise.App.ViewModels;
using DiskWise.Core.Operations;

namespace DiskWise.App.Tests;

public class RecycleTests
{
    private readonly SpaceFakes _fakes = new();

    public RecycleTests() => CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

    private async Task<SpaceViewModel> Scanned()
    {
        var space = _fakes.Create();
        await space.LoadCommand.ExecuteAsync(null);
        await space.ScanCommand.ExecuteAsync(null);
        return space;
    }

    [Fact]
    public async Task Asks_first_and_then_recycles_exactly_the_checked_file()
    {
        var space = await Scanned();
        await space.RecycleCommand.ExecuteAsync(@"C:\root.bin");

        var question = Assert.Single(_fakes.Questions);
        Assert.Equal("Move root.bin to the Recycle Bin?", question.Question);
        Assert.Contains("30.0 GB", question.Details);
        Assert.Contains("until you empty the bin", question.Details);
        Assert.Equal("Move to Recycle Bin", question.Action);
        Assert.False(question.Permanent);
        Assert.Equal([new PlannedFile(@"C:\root.bin", SpaceFakes.Identity)], _fakes.Recycled);
        Assert.StartsWith("root.bin is in the Recycle Bin.", space.Notice);
    }

    [Fact]
    public async Task Changes_nothing_when_the_user_cancels()
    {
        _fakes.Confirms = false;
        var space = await Scanned();
        await space.RecycleCommand.ExecuteAsync(@"C:\root.bin");

        Assert.Single(_fakes.Questions);
        Assert.Empty(_fakes.Recycled);
        Assert.Null(space.Notice);
    }

    [Fact]
    public async Task Explains_a_refused_file_without_asking()
    {
        _fakes.CheckProblem = SkipReason.Protected;
        var space = await Scanned();
        await space.RecycleCommand.ExecuteAsync(@"C:\root.bin");

        Assert.Empty(_fakes.Questions);
        Assert.Empty(_fakes.Recycled);
        Assert.StartsWith("root.bin was left alone. It is in a protected place", space.Notice);
    }

    [Fact]
    public async Task Never_reports_a_failure_as_success()
    {
        _fakes.RecycleProblem = SkipReason.CannotRecycle;
        var space = await Scanned();
        await space.RecycleCommand.ExecuteAsync(@"C:\Big\Inner\movie.mkv");

        Assert.StartsWith("movie.mkv was left alone. It does not fit in the Recycle Bin", space.Notice);
        Assert.Contains(space.BiggestFiles, f => f.Name == "movie.mkv");
    }

    [Fact]
    public async Task Does_not_claim_the_file_was_left_alone_when_that_is_unknown()
    {
        _fakes.RecycleProblem = SkipReason.Unconfirmed;
        var space = await Scanned();
        await space.RecycleCommand.ExecuteAsync(@"C:\root.bin");

        Assert.DoesNotContain("left alone", space.Notice);
        Assert.Contains("did not confirm", space.Notice);
    }

    [Fact]
    public async Task A_recycled_file_leaves_the_lists_and_does_not_come_back()
    {
        var space = await Scanned();
        await space.RecycleCommand.ExecuteAsync(@"C:\Big\Inner\movie.mkv");
        Assert.Empty(space.BiggestFiles);

        // The page keeps the scan, so choosing the drive again must not show the file again.
        space.SelectedTarget = space.Targets[1];
        space.SelectedTarget = space.Targets[0];
        Assert.Empty(space.BiggestFiles);
    }

    [Fact]
    public async Task Is_offered_for_files_only()
    {
        var space = await Scanned();

        Assert.Null(space.Rows.Single(r => r.Name == "Big").FilePath);
        Assert.Equal(@"C:\root.bin", space.Rows.Single(r => r.Name == "root.bin").FilePath);
        Assert.False(space.RecycleCommand.CanExecute(null));
        Assert.True(space.RecycleCommand.CanExecute(@"C:\root.bin"));
        Assert.Null(space.RecycleUnavailableText);
    }

    [Fact]
    public async Task Is_off_and_says_why_while_recycling_is_unavailable()
    {
        _fakes.IsRecyclingAvailable = false;
        var space = await Scanned();

        Assert.False(space.RecycleCommand.CanExecute(@"C:\root.bin"));
        Assert.StartsWith("Not available yet.", space.RecycleUnavailableText);
        Assert.Empty(_fakes.Questions);
    }

    [Fact]
    public void Every_reason_has_its_own_words()
    {
        var texts = Enum.GetValues<SkipReason>().Select(SkipReasonText.Format).ToList();
        Assert.Equal(texts.Count, texts.Distinct().Count());
    }
}
