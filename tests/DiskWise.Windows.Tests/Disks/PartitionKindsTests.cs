using DiskWise.Core.Disks;
using DiskWise.Windows.Disks;

namespace DiskWise.Windows.Tests.Disks;

public class PartitionKindsTests
{
    [Theory]
    [InlineData("{c12a7328-f81f-11d2-ba4b-00a0c93ec93b}", PartitionKind.System)]
    [InlineData("{E3C9E316-0B5C-4DB8-817D-F92DF00215AE}", PartitionKind.Reserved)]
    [InlineData("{de94bba4-06d1-4d40-a16a-bfd50179d6ac}", PartitionKind.Recovery)]
    [InlineData("{ebd0a0a2-b9e5-4433-87c0-68b6b72699c7}", PartitionKind.Data)]
    [InlineData("{0fc63daf-8483-4772-8e79-3d69d8477de4}", PartitionKind.Other)]
    public void Reads_GPT_types(string type, PartitionKind expected) =>
        Assert.Equal(expected, PartitionKinds.From(type, null, isBoot: false, isSystem: false));

    [Theory]
    [InlineData(7, false, PartitionKind.Data)]
    [InlineData(12, false, PartitionKind.Data)]
    [InlineData(7, true, PartitionKind.System)]
    [InlineData(39, false, PartitionKind.Recovery)]
    [InlineData(131, false, PartitionKind.Other)]
    public void Reads_MBR_types(int type, bool isSystem, PartitionKind expected) =>
        Assert.Equal(expected, PartitionKinds.From(null, type, isBoot: false, isSystem));

    [Fact]
    public void Partition_Windows_runs_from_wins_over_system() =>
        Assert.Equal(PartitionKind.Windows, PartitionKinds.From(null, 7, isBoot: true, isSystem: true));

    [Theory]
    [InlineData(5, true)]
    [InlineData(15, true)]
    [InlineData(7, false)]
    [InlineData(null, false)]
    public void Extended_partitions_are_only_containers(int? type, bool expected) =>
        Assert.Equal(expected, PartitionKinds.IsContainer(type));
}
