using DiskWise.Core;
using DiskWise.Core.Disks;

namespace DiskWise.App.ViewModels;

/// <summary>One partition, or one piece of unallocated space, on the partition map.</summary>
public sealed class PartitionItem(PartitionInfo partition)
{
    public string Name { get; } = PartitionText.Name(partition);

    public long Size { get; } = partition.Size;

    public string SizeLabel { get; } = SizeText.Format(partition.Size);

    public string Explanation { get; } = PartitionText.Explain(partition);

    public bool HasLetter { get; } = partition.DriveLetter is not null;

    // Read aloud by screen readers.
    public override string ToString() => $"{Name}, {SizeLabel}";
}
