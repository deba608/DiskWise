using DiskWise.App.Controls;

namespace DiskWise.App.Tests;

public class PartitionWidthsTests
{
    [Fact]
    public void Widths_follow_size_when_there_is_room() =>
        Assert.Equal([100, 300], PartitionWidths.Calculate([1, 3], 400, 50));

    [Fact]
    public void Small_partitions_keep_the_minimum_and_the_rest_share_what_is_left()
    {
        var widths = PartitionWidths.Calculate([1, 1000, 3000], 480, 80);

        Assert.Equal([80, 100, 300], widths);
    }

    [Fact]
    public void Shares_equally_when_even_the_minimum_does_not_fit() =>
        Assert.Equal([50, 50], PartitionWidths.Calculate([1, 1000], 100, 80));

    [Fact]
    public void Always_fills_the_exact_width()
    {
        // The real layout that has tiny partitions between large ones.
        var widths = PartitionWidths.Calculate([200, 16, 51200, 333651, 918, 102398], 800, 84);

        Assert.Equal(800, widths.Sum(), 6);
        Assert.All(widths, w => Assert.True(w >= 84));
    }

    [Fact]
    public void No_partitions_gives_no_widths() => Assert.Empty(PartitionWidths.Calculate([], 100, 10));
}
