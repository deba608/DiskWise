using System.Globalization;
using DiskWise.App.ViewModels;
using DiskWise.Core.Operations;

namespace DiskWise.App.Tests;

public sealed class HistoryViewModelTests
{
    private const string Folder = @"C:\Sample";

    public HistoryViewModelTests() => CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

    private static HistoryRow Row(string type, RunCounts? counts, string? source = null, DateTime? when = null) =>
        new(new PastRun(when ?? new DateTime(2026, 3, 4, 10, 20, 0), type, "Could not read this run. Refresh to retry.",
            Source: source, Counts: counts));

    public static TheoryData<string, RunCounts, string?, string, string> Runs => new()
    {
        { "Clean", new(7, 5, 2, 0, 1), null, "Cleaned 7 files", "5 permanent · 2 in the Recycle Bin · 1 skipped or unconfirmed" },
        { "Clean", new(1, 1, 0, 0, 0), null, "Cleaned 1 file", "1 permanent" },
        { "Clean", new(7500, 7500, 0, 0, 1200), null, "Cleaned 7,500 files", "7,500 permanent · 1,200 skipped or unconfirmed" },
        { "Organize", new(52, 0, 0, 0, 0), Folder, "Organized 52 files", Folder },
        { "Organize", new(52, 0, 0, 52, 0), Folder, "Organized 52 files", "52 restored · " + Folder },
        { "Organize", new(0, 0, 0, 0, 1), null, "Organized 0 files", "1 skipped or unconfirmed" },
    };

    [Theory]
    [MemberData(nameof(Runs))]
    public void Row_says_what_happened(string type, RunCounts counts, string? source, string title, string details)
    {
        var row = Row(type, counts, source);
        Assert.Equal(title, row.Title);
        Assert.Equal(details, row.Details);
        Assert.Equal("03/04/2026 10:20", row.When);
        Assert.Equal($"{title}, 03/04/2026 10:20, {details}", row.ToString());
    }

    [Fact]
    public void Unreadable_run_says_so_and_shows_no_date()
    {
        var row = Row("Clean", null, when: DateTime.MinValue);
        Assert.Equal("Could not read this run", row.Title);
        Assert.Equal("Could not read this run. Refresh to retry.", row.Details);
        Assert.Equal("", row.When);
    }
}
