using DiskWise.Core.Apps;
using DiskWise.Windows.Apps;

namespace DiskWise.Windows.Tests.Apps;

public class InstalledAppProviderTests
{
    private static InstalledApp? Read(params (string Name, object Value)[] values) =>
        InstalledAppProvider.ToApp(name => values.FirstOrDefault(v => v.Name == name).Value);

    [Fact]
    public void Size_is_reported_in_kilobytes() =>
        Assert.Equal(
            new InstalledApp("Editor", "Maker", 2048 * 1024L),
            Read(("DisplayName", " Editor "), ("Publisher", "Maker"), ("EstimatedSize", 2048)));

    [Fact]
    public void Missing_or_zero_size_is_unknown()
    {
        Assert.Null(Read(("DisplayName", "A"))!.EstimatedSize);
        Assert.Null(Read(("DisplayName", "A"), ("EstimatedSize", 0))!.EstimatedSize);
        Assert.Null(Read(("DisplayName", "A"), ("EstimatedSize", "text"))!.EstimatedSize);
    }

    [Fact]
    public void Entries_Windows_hides_are_left_out()
    {
        Assert.Null(Read(("Publisher", "No name")));
        Assert.Null(Read(("DisplayName", "Part"), ("SystemComponent", 1)));
        Assert.Null(Read(("DisplayName", "Update"), ("ParentKeyName", "Office")));
    }

    // Read-only check against the PC running the tests.
    [Fact]
    public async Task Reads_this_pc_without_repeats()
    {
        var apps = await new InstalledAppProvider().ReadAsync(CancellationToken.None);

        Assert.Equal(apps.Count, apps.Distinct().Count());
        Assert.All(apps, a => Assert.False(string.IsNullOrWhiteSpace(a.Name)));
    }
}
