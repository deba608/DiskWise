namespace DiskWise.Core.Disks;

public interface IDiskInfoProvider
{
    Task<DiskReport> ReadAsync(CancellationToken cancellationToken);

    /// <summary>Reads only the lettered drives, which is quicker.</summary>
    Task<IReadOnlyList<DriveSummary>> ReadDrivesAsync(CancellationToken cancellationToken);
}
