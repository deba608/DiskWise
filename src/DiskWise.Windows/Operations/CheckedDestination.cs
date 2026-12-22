using DiskWise.Core.Operations;

namespace DiskWise.Windows.Operations;

/// <summary>A free path that a file may be moved to. Its folders stay in place until this is disposed.</summary>
internal sealed class CheckedDestination : IDisposable
{
    private readonly HeldFolders _folders;

    private CheckedDestination(string path, HeldFolders folders)
    {
        Path = path;
        _folders = folders;
    }

    public string Path { get; }

    /// <summary>Returns the problem, or null when the path is safe and free.</summary>
    public static SkipReason? TryOpen(
        string path, ulong volume, CleanupFolder? folder, ProtectedLocations locations, out CheckedDestination? destination)
    {
        destination = null;
        var problem = PathRules.Check(path, folder, locations, out var plain);
        if (problem is not null)
        {
            return problem;
        }

        problem = HeldFolders.TryHold(plain, out var folders)
            ?? (ProtectedLocations.IsInRepository(plain) ? SkipReason.Protected : (SkipReason?)null)
            ?? (folders.Volume != volume ? SkipReason.DifferentDrive : (SkipReason?)null)
            ?? CheckIsFree(plain);
        if (problem is not null)
        {
            folders.Dispose();
            return problem;
        }

        destination = new(plain, folders);
        return null;
    }

    public void Dispose() => _folders.Dispose();

    private static SkipReason? CheckIsFree(string path)
    {
        using var existing = NativeFile.OpenForChecking(path);
        var found = existing.IsInvalid ? NativeFile.LastProblem() : SkipReason.DestinationExists;
        return found == SkipReason.Missing ? null : found;
    }

}
