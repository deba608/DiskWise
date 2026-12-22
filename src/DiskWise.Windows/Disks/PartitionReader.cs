using System.Globalization;
using System.Management;
using DiskWise.Core.Disks;

namespace DiskWise.Windows.Disks;

/// <summary>Reads disks and partitions from Windows storage management. It never changes them.</summary>
internal static class PartitionReader
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    public static IReadOnlyList<DiskInfo> Read(CancellationToken cancellationToken)
    {
        var partitions = Query(
            "SELECT DiskNumber, DriveLetter, Offset, Size, GptType, MbrType, IsBoot, IsSystem FROM MSFT_Partition",
            row => (
                Disk: Number(row, "DiskNumber"),
                MbrType: (int?)Number(row, "MbrType"),
                Info: new PartitionInfo(
                    Number(row, "Offset") ?? 0,
                    Number(row, "Size") ?? 0,
                    PartitionKinds.From(
                        row["GptType"] as string,
                        (int?)Number(row, "MbrType"),
                        row["IsBoot"] is true,
                        row["IsSystem"] is true),
                    Letter(row["DriveLetter"]))),
            cancellationToken)
            .Where(p => !PartitionKinds.IsContainer(p.MbrType))
            .ToLookup(p => p.Disk, p => p.Info);

        return Query(
            "SELECT Number, FriendlyName, Size, HealthStatus FROM MSFT_Disk",
            row => (Number: Number(row, "Number"), Model: row["FriendlyName"] as string, Size: Number(row, "Size"),
                Health: DiskHealthText.From(Number(row, "HealthStatus"))),
            cancellationToken)
            .Where(d => d.Number is not null)
            .OrderBy(d => d.Number)
            .Select(d => new DiskInfo(
                (int)d.Number!.Value,
                string.IsNullOrWhiteSpace(d.Model) ? null : d.Model.Trim(),
                d.Size,
                PartitionLayout.Arrange(d.Size, partitions[d.Number]),
                d.Health))
            .ToList();
    }

    private static List<T> Query<T>(string query, Func<ManagementBaseObject, T> read, CancellationToken cancellationToken)
    {
        using var searcher = new ManagementObjectSearcher(
            new ManagementScope(@"root\Microsoft\Windows\Storage"),
            new ObjectQuery(query),
            new System.Management.EnumerationOptions { Timeout = Timeout, ReturnImmediately = true, Rewindable = false });
        using var rows = searcher.Get();

        var result = new List<T>();
        foreach (var row in rows)
        {
            using (row)
            {
                cancellationToken.ThrowIfCancellationRequested();
                result.Add(read(row));
            }
        }

        return result;
    }

    private static long? Number(ManagementBaseObject row, string name) =>
        row[name] is { } value ? Convert.ToInt64(value, CultureInfo.InvariantCulture) : null;

    // Windows reports a partition without a letter as character zero.
    private static string? Letter(object? value) =>
        value is char letter && char.IsAsciiLetter(letter) ? $"{char.ToUpperInvariant(letter)}:" : null;
}
