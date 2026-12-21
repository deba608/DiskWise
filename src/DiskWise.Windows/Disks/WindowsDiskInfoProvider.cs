using System.Management;
using System.Runtime.InteropServices;
using DiskWise.Core.Disks;

namespace DiskWise.Windows.Disks;

public sealed class WindowsDiskInfoProvider : IDiskInfoProvider
{
    private readonly Func<CancellationToken, IReadOnlyList<DiskInfo>> _readPartitions;

    public WindowsDiskInfoProvider()
        : this(PartitionReader.Read)
    {
    }

    public WindowsDiskInfoProvider(Func<CancellationToken, IReadOnlyList<DiskInfo>> readPartitions) =>
        _readPartitions = readPartitions;

    public Task<DiskReport> ReadAsync(CancellationToken cancellationToken) =>
        Task.Run(() => Read(cancellationToken), cancellationToken);

    public Task<IReadOnlyList<DriveSummary>> ReadDrivesAsync(CancellationToken cancellationToken) =>
        Task.Run<IReadOnlyList<DriveSummary>>(ReadDrives, cancellationToken);

    private DiskReport Read(CancellationToken cancellationToken)
    {
        var drives = ReadDrives();
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            return new DiskReport(drives, _readPartitions(cancellationToken), PartitionsAvailable: true);
        }
        catch (Exception problem) when (problem is ManagementException or UnauthorizedAccessException or COMException)
        {
            return new DiskReport(drives, [], PartitionsAvailable: false);
        }
    }

    // Network drives are left out: they are not in this PC, and a missing one can block for a long time.
    private static List<DriveSummary> ReadDrives() =>
        DriveInfo.GetDrives()
            .Where(d => d.DriveType is DriveType.Fixed or DriveType.Removable)
            .Select(ReadDrive)
            .ToList();

    private static DriveSummary ReadDrive(DriveInfo drive)
    {
        var name = drive.Name.TrimEnd('\\');
        try
        {
            var label = string.IsNullOrWhiteSpace(drive.VolumeLabel) ? null : drive.VolumeLabel;
            return new DriveSummary(name, label, drive.TotalSize, drive.TotalFreeSpace);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            // Empty card readers and locked drives still have a letter, but no sizes.
            return new DriveSummary(name, null, null, null);
        }
    }
}
