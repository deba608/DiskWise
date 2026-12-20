using DiskWise.Core.Disks;

namespace DiskWise.Core.Tests.Disks;

public class PartitionTextTests
{
    [Theory]
    [InlineData(PartitionKind.Data, "D:", "D:")]
    [InlineData(PartitionKind.Data, null, "No letter")]
    [InlineData(PartitionKind.System, null, "System")]
    [InlineData(PartitionKind.Recovery, null, "Recovery")]
    public void Name_uses_the_drive_letter_when_there_is_one(PartitionKind kind, string? letter, string expected) =>
        Assert.Equal(expected, PartitionText.Name(new(0, 1, kind, letter)));

    [Fact]
    public void Every_kind_is_explained()
    {
        foreach (var kind in Enum.GetValues<PartitionKind>())
        {
            Assert.EndsWith(".", PartitionText.Explain(new(0, 1, kind, null)));
        }
    }

    [Theory]
    [InlineData(PartitionKind.System)]
    [InlineData(PartitionKind.Reserved)]
    [InlineData(PartitionKind.Recovery)]
    [InlineData(PartitionKind.Other)]
    public void Partitions_Windows_needs_say_leave_it_alone(PartitionKind kind) =>
        Assert.Contains("Leave it alone.", PartitionText.Explain(new(0, 1, kind, null)));
}
