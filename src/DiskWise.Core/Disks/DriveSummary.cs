namespace DiskWise.Core.Disks;

public enum SpaceLevel
{
    Unknown,
    Normal,
    Low,
    VeryLow,
}

/// <summary>A lettered drive. A size is null when Windows did not report it.</summary>
public sealed record DriveSummary(string Name, string? Label, long? TotalBytes, long? FreeBytes)
{
    public long? UsedBytes => TotalBytes - FreeBytes;

    public double? UsedShare => TotalBytes > 0 && UsedBytes is { } used ? (double)used / TotalBytes : null;

    public SpaceLevel Level => UsedShare switch
    {
        null => SpaceLevel.Unknown,
        > 0.95 => SpaceLevel.VeryLow,
        > 0.85 => SpaceLevel.Low,
        _ => SpaceLevel.Normal,
    };
}
