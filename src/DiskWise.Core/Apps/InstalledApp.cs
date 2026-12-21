namespace DiskWise.Core.Apps;

/// <param name="EstimatedSize">What the app reported when it was installed, or null when it reported nothing.</param>
public sealed record InstalledApp(string Name, string? Publisher, long? EstimatedSize);

public interface IInstalledAppProvider
{
    Task<IReadOnlyList<InstalledApp>> ReadAsync(CancellationToken cancellationToken);
}
