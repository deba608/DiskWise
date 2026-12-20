using DiskWise.Core.Disks;

namespace DiskWise.Core.Tests.Disks;

public class PartitionLayoutTests
{
    private const long MB = 1024 * 1024;

    private static PartitionInfo Part(long offset, long size) => new(offset, size, PartitionKind.Data, null);

    [Fact]
    public void Partitions_are_ordered_by_position_on_the_disk()
    {
        var result = PartitionLayout.Arrange(101 * MB, [Part(51 * MB, 50 * MB), Part(MB, 50 * MB)]);

        Assert.Equal([MB, 51 * MB], result.Select(p => p.Offset));
    }

    [Fact]
    public void Empty_space_between_and_after_partitions_is_shown()
    {
        var result = PartitionLayout.Arrange(100 * MB, [Part(MB, 10 * MB), Part(31 * MB, 20 * MB)]);

        Assert.Equal(
            [PartitionKind.Data, PartitionKind.Unallocated, PartitionKind.Data, PartitionKind.Unallocated],
            result.Select(p => p.Kind));
        Assert.Equal(20 * MB, result[1].Size);
        Assert.Equal(49 * MB, result[3].Size);
    }

    [Fact]
    public void Alignment_gaps_under_2_MB_are_ignored()
    {
        // Real layout: Windows leaves about 1.3 MB at the end, which Disk Management does not show.
        var result = PartitionLayout.Arrange(512110190592, [Part(MB, 512108789760 - MB)]);

        Assert.Single(result);
    }

    [Fact]
    public void Unknown_disk_size_adds_no_space_at_the_end() =>
        Assert.Single(PartitionLayout.Arrange(null, [Part(MB, 10 * MB)]));

    [Fact]
    public void Empty_disk_is_all_unallocated()
    {
        var only = Assert.Single(PartitionLayout.Arrange(100 * MB, []));

        Assert.Equal((PartitionKind.Unallocated, 100 * MB), (only.Kind, only.Size));
    }
}
