namespace DiskWise.Core.Operations;

/// <summary>One file in a plan, exactly as it was when the user saw it.</summary>
public sealed record PlannedFile(string Path, FileIdentity Identity);

/// <summary>A folder named by a built-in cleanup rule. Only built-in rules may create one.</summary>
public sealed class CleanupFolder
{
    internal CleanupFolder(string path, bool allowsPermanentDelete)
    {
        Path = path;
        AllowsPermanentDelete = allowsPermanentDelete;
    }

    public string Path { get; }

    /// <summary>True only for rules marked permanent.</summary>
    public bool AllowsPermanentDelete { get; }

    internal Dictionary<string, FileIdentity> Subfolders { get; } = new(StringComparer.OrdinalIgnoreCase);
    internal string? Browser { get; init; }
    internal DateTime? CreatedBefore { get; init; }
}

/// <param name="Plan">The file to act on, or null when it must be left alone.</param>
public sealed record FileCheck(string Path, PlannedFile? Plan, SkipReason? Problem);

/// <summary>Checks files and records their identity for a plan. It changes nothing.</summary>
public interface IFileChecker
{
    /// <param name="folder">Set when the files were found by a built-in cleanup rule.</param>
    Task<IReadOnlyList<FileCheck>> CheckAsync(
        IReadOnlyList<string> paths, CleanupFolder? folder, CancellationToken cancellationToken);
}
