namespace DiskWise.Core.Disks;

public interface IDiskInfoProvider
{
    Task<DiskReport> ReadAsync(CancellationToken cancellationToken);
}
