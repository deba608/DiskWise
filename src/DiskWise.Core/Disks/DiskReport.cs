namespace DiskWise.Core.Disks;

public enum PartitionKind
{
    Windows,
    Data,
    System,
    Reserved,
    Recovery,
    Other,
    Unallocated,
}

public sealed record PartitionInfo(long Offset, long Size, PartitionKind Kind, string? DriveLetter);

/// <summary>A physical disk, with its partitions and empty space in order.</summary>
public sealed record DiskInfo(int Number, string? Model, long? Size, IReadOnlyList<PartitionInfo> Partitions,
    DiskHealth Health = DiskHealth.Unknown);

/// <param name="PartitionsAvailable">False when Windows did not share partition details.</param>
public sealed record DiskReport(
    IReadOnlyList<DriveSummary> Drives,
    IReadOnlyList<DiskInfo> Disks,
    bool PartitionsAvailable);
