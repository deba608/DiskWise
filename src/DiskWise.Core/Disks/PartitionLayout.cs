namespace DiskWise.Core.Disks;

public static class PartitionLayout
{
    // Partitions start on 1 MB steps, so smaller gaps are only alignment and cannot be used.
    private const long SmallestGap = 2 * 1024 * 1024;

    /// <summary>Puts partitions in disk order and adds entries for unallocated space.</summary>
    public static IReadOnlyList<PartitionInfo> Arrange(long? diskSize, IEnumerable<PartitionInfo> partitions)
    {
        var result = new List<PartitionInfo>();
        long end = 0;

        foreach (var partition in partitions.OrderBy(p => p.Offset))
        {
            AddGap(result, end, partition.Offset);
            result.Add(partition);
            end = Math.Max(end, partition.Offset + partition.Size);
        }

        AddGap(result, end, diskSize ?? end);
        return result;
    }

    private static void AddGap(List<PartitionInfo> result, long from, long to)
    {
        if (to - from >= SmallestGap)
        {
            result.Add(new PartitionInfo(from, to - from, PartitionKind.Unallocated, null));
        }
    }
}
