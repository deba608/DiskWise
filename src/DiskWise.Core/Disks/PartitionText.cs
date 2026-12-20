namespace DiskWise.Core.Disks;

/// <summary>Plain names and explanations for partitions.</summary>
public static class PartitionText
{
    public static string Name(PartitionInfo partition) => partition.DriveLetter ?? partition.Kind switch
    {
        PartitionKind.Windows or PartitionKind.Data => "No letter",
        PartitionKind.System => "System",
        PartitionKind.Reserved => "Reserved",
        PartitionKind.Recovery => "Recovery",
        PartitionKind.Unallocated => "Unallocated",
        _ => "Other",
    };

    public static string Explain(PartitionInfo partition) => partition.Kind switch
    {
        PartitionKind.Windows => "Windows is installed here.",
        PartitionKind.Data when partition.DriveLetter is null =>
            "This has no drive letter, so it does not appear in File Explorer.",
        PartitionKind.Data => "A drive for your files and apps.",
        PartitionKind.System => "This holds the files that start your PC. Leave it alone.",
        PartitionKind.Reserved => "Windows keeps this small space for managing the disk. Leave it alone.",
        PartitionKind.Recovery => "Windows uses this to repair itself. Leave it alone.",
        PartitionKind.Unallocated => "This space is not part of any drive, so it is not being used.",
        _ => "DiskWise does not know this type. Leave it alone.",
    };
}
