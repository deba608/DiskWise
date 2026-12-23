using System.Globalization;
using DiskWise.App.ViewModels;
using DiskWise.Core.Disks;

namespace DiskWise.App.Tests;

public class OverviewViewModelTests
{
    private const long GB = 1024L * 1024 * 1024;

    public OverviewViewModelTests() => CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

    private static DiskReport Report(DriveSummary drive, bool partitions = true) => new(
        [drive],
        partitions
            ? [new(0, "Model X", 100 * GB, [new(0, GB, PartitionKind.Recovery, null), new(GB, 99 * GB, PartitionKind.Data, "D:")], DiskHealth.Healthy)]
            : [],
        partitions);

    private static async Task<OverviewViewModel> Load(DiskReport report)
    {
        var overview = new OverviewViewModel(new FakeDiskInfoProvider(() => report));
        await overview.LoadCommand.ExecuteAsync(null);
        return overview;
    }

    [Fact]
    public async Task Shows_used_total_and_free_space()
    {
        var row = Assert.Single((await Load(Report(new("D:", "Photos", 100 * GB, 40 * GB)))).Drives);

        Assert.Equal("Photos (D:)", row.Title);
        Assert.Equal("60.0 GB used of 100.0 GB", row.UsedText);
        Assert.Equal("40.0 GB free", row.FreeText);
        Assert.Equal(60, row.UsedPercent);
        Assert.Null(row.Warning);
    }

    [Theory]
    [InlineData(10, "Low on space")]
    [InlineData(2, "Very low on space")]
    public async Task Low_space_is_said_in_words(long freeGb, string expected) =>
        Assert.Equal(expected, (await Load(Report(new("D:", null, 100 * GB, freeGb * GB)))).Drives[0].Warning);

    [Fact]
    public async Task Missing_size_says_not_available()
    {
        var row = (await Load(Report(new("F:", null, null, null)))).Drives[0];

        Assert.Equal("Local drive (F:)", row.Title);
        Assert.Equal("Size not available", row.UsedText);
        Assert.False(row.HasSizes);
    }

    [Fact]
    public async Task Disk_row_announces_the_disk_number_model_capacity_and_health()
    {
        var disk = Assert.Single((await Load(Report(new("D:", null, GB, GB)))).Disks);
        Assert.Equal("Disk 0, Model X, 100.0 GB. Health: Windows reports no problems.", disk.ToString());
    }

    [Theory]
    [InlineData(DiskHealth.Healthy, false)]
    [InlineData(DiskHealth.Unknown, false)]
    [InlineData(DiskHealth.Warning, true)]
    [InlineData(DiskHealth.Unhealthy, true)]
    public void Disk_needs_attention_only_when_windows_reports_a_problem(DiskHealth health, bool expected) =>
        Assert.Equal(expected, new DiskMap(new(0, null, null, [], health)).NeedsAttention);

    [Fact]
    public async Task Selecting_a_partition_explains_it()
    {
        var disk = Assert.Single((await Load(Report(new("D:", null, GB, GB)))).Disks);
        Assert.Equal("Select a partition to see what it is for.", disk.SelectedText);

        disk.Selected = disk.Partitions[0];

        Assert.Equal("Recovery, 1.0 GB. Windows uses this to repair itself. Leave it alone.", disk.SelectedText);
    }

    [Fact]
    public async Task Missing_disk_details_say_not_available()
    {
        var report = new DiskReport([], [new(1, null, null, [])], true);

        Assert.Equal("Model not available, size not available", (await Load(report)).Disks[0].Detail);
    }

    [Fact]
    public async Task Says_when_partition_details_are_missing()
    {
        Assert.Null((await Load(Report(new("D:", null, GB, GB)))).Notice);

        var overview = await Load(Report(new("D:", null, GB, GB), partitions: false));

        Assert.Equal("Partition details are not available. Windows did not share them.", overview.Notice);
        Assert.Single(overview.Drives);
    }

    [Fact]
    public async Task Unexpected_problem_shows_a_plain_message_and_can_be_retried()
    {
        var fail = true;
        var overview = new OverviewViewModel(new FakeDiskInfoProvider(
            () => fail ? throw new InvalidOperationException("raw detail") : Report(new("D:", null, GB, GB))));

        await overview.LoadCommand.ExecuteAsync(null);
        Assert.Equal("Could not read your drives. Press F5 to try again.", overview.Notice);

        fail = false;
        await overview.LoadCommand.ExecuteAsync(null);
        Assert.Null(overview.Notice);
        Assert.Single(overview.Drives);
    }
}
