using DiskWise.Core.Disks;

namespace DiskWise.App.Tests;

internal sealed class FakeDiskInfoProvider(Func<DiskReport> read) : IDiskInfoProvider
{
    public int Reads { get; private set; }

    public Task<DiskReport> ReadAsync(CancellationToken cancellationToken)
    {
        Reads++;
        return Task.FromResult(read());
    }
}
