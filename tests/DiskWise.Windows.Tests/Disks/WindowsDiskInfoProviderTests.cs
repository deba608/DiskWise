using System.Management;
using DiskWise.Windows.Disks;

namespace DiskWise.Windows.Tests.Disks;

public class WindowsDiskInfoProviderTests
{
    [Fact]
    public async Task Drives_are_still_shown_when_partition_details_are_denied()
    {
        var provider = new WindowsDiskInfoProvider(_ => throw new ManagementException("denied"));

        var report = await provider.ReadAsync(CancellationToken.None);

        Assert.False(report.PartitionsAvailable);
        Assert.Empty(report.Disks);
        Assert.Contains(report.Drives, d => d.Name == SystemDrive);
    }

    [Fact]
    public async Task Cancelled_read_stops()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new WindowsDiskInfoProvider().ReadAsync(source.Token));
    }

    // Read-only check against the PC running the tests.
    [Fact]
    public async Task Reads_the_real_disks()
    {
        var report = await new WindowsDiskInfoProvider().ReadAsync(CancellationToken.None);

        var system = Assert.Single(report.Drives, d => d.Name == SystemDrive);
        Assert.True(system.TotalBytes > 0);
        Assert.True(report.PartitionsAvailable);
        Assert.Contains(report.Disks.SelectMany(d => d.Partitions), p => p.DriveLetter == SystemDrive);
    }

    private static string SystemDrive => Path.GetPathRoot(Environment.SystemDirectory)!.TrimEnd('\\');
}
