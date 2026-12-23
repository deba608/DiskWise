using DiskWise.Core;
using DiskWise.Core.Disks;

namespace DiskWise.App.ViewModels;

/// <summary>One drive as shown in the list on Overview.</summary>
public sealed class DriveRow(DriveSummary drive)
{
    public DriveSummary Drive => drive;

    /// <summary>The letter, such as "C:".</summary>
    public string Name { get; } = drive.Name;

    public string Title { get; } = $"{drive.Label ?? "Local drive"} ({drive.Name})";

    public bool HasSizes { get; } = drive.UsedShare is not null;

    public double UsedPercent { get; } = (drive.UsedShare ?? 0) * 100;

    public string UsedText { get; } = drive.UsedShare is null
        ? "Size not available"
        : $"{SizeText.Format(drive.UsedBytes)} used of {SizeText.Format(drive.TotalBytes)}";

    public string FreeText { get; } = drive.UsedShare is null ? "" : $"{SizeText.Format(drive.FreeBytes)} free";

    public SpaceLevel Level { get; } = drive.Level;

    public string? Warning { get; } = drive.Level switch
    {
        SpaceLevel.Low => "Low on space",
        SpaceLevel.VeryLow => "Very low on space",
        _ => null,
    };

    // Read aloud by screen readers.
    public override string ToString() =>
        string.Join(", ", new[] { Title, UsedText, FreeText, Warning }.Where(t => !string.IsNullOrEmpty(t)));
}
