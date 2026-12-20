using DiskWise.Core.Disks;

namespace DiskWise.Core.Tests.Disks;

public class DriveSummaryTests
{
    [Theory]
    [InlineData(1000, 150, SpaceLevel.Normal)]
    [InlineData(1000, 149, SpaceLevel.Low)]
    [InlineData(1000, 50, SpaceLevel.Low)]
    [InlineData(1000, 49, SpaceLevel.VeryLow)]
    [InlineData(1000, 0, SpaceLevel.VeryLow)]
    public void Warns_below_15_percent_and_more_strongly_below_5(long total, long free, SpaceLevel expected) =>
        Assert.Equal(expected, new DriveSummary("C:", null, total, free).Level);

    [Fact]
    public void Used_space_is_total_minus_free() =>
        Assert.Equal(700, new DriveSummary("C:", null, 1000, 300).UsedBytes);

    [Theory]
    [InlineData(null, null)]
    [InlineData(1000L, null)]
    [InlineData(0L, 0L)]
    public void Missing_sizes_give_no_warning_and_no_share(long? total, long? free)
    {
        var drive = new DriveSummary("C:", null, total, free);

        Assert.Equal(SpaceLevel.Unknown, drive.Level);
        Assert.Null(drive.UsedShare);
    }
}
