using DiskWise.Core.Disks;

namespace DiskWise.Windows.Disks;

/// <summary>Turns the type codes stored on a disk into the kinds shown to users.</summary>
public static class PartitionKinds
{
    public static PartitionKind From(string? gptType, int? mbrType, bool isBoot, bool isSystem)
    {
        // In Windows terms "boot" holds Windows itself and "system" holds the startup files.
        if (isBoot)
        {
            return PartitionKind.Windows;
        }

        if (isSystem)
        {
            return PartitionKind.System;
        }

        return Guid.TryParse(gptType, out var type) ? FromGpt(type) : FromMbr(mbrType);
    }

    /// <summary>An extended partition only wraps others, which Windows lists separately.</summary>
    public static bool IsContainer(int? mbrType) => mbrType is 0x05 or 0x0F;

    private static PartitionKind FromGpt(Guid type) => type.ToString() switch
    {
        "c12a7328-f81f-11d2-ba4b-00a0c93ec93b" => PartitionKind.System,
        "e3c9e316-0b5c-4db8-817d-f92df00215ae" => PartitionKind.Reserved,
        "de94bba4-06d1-4d40-a16a-bfd50179d6ac" => PartitionKind.Recovery,
        "ebd0a0a2-b9e5-4433-87c0-68b6b72699c7" => PartitionKind.Data,
        _ => PartitionKind.Other,
    };

    private static PartitionKind FromMbr(int? type) => type switch
    {
        0x01 or 0x04 or 0x06 or 0x07 or 0x0B or 0x0C or 0x0E => PartitionKind.Data,
        0x27 => PartitionKind.Recovery,
        0xEF => PartitionKind.System,
        _ => PartitionKind.Other,
    };
}
