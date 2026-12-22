namespace DiskWise.Core.Operations;

/// <param name="Problem">Why the file was left alone, or null when the action was done and confirmed.</param>
public sealed record FileOutcome(string Path, SkipReason? Problem)
{
    public bool Succeeded => Problem is null;
}

/// <summary>
/// The only way DiskWise removes files. Each file is checked again just before it is removed.
/// Cancelling stops before the next file. The outcomes so far are returned, never thrown away.
/// </summary>
public interface IFileRemover
{
    Task<IReadOnlyList<FileOutcome>> RemoveEmptiedFoldersAsync(
        CleanupFolder folder, IReadOnlyList<string> deletedFiles, CancellationToken token) =>
        Task.FromResult<IReadOnlyList<FileOutcome>>([]);

    Task<SkipReason?> EmptyBinAsync(Cleanup.BinInfo approved, CancellationToken token) =>
        Task.FromResult<SkipReason?>(SkipReason.RecyclingUnavailable);

    /// <summary>False while recycling cannot be tied to the checked file. Recycling then changes nothing.</summary>
    bool IsRecyclingAvailable { get; }

    /// <summary>Moves files to the Recycle Bin. A file that cannot be recycled stays where it is.</summary>
    /// <param name="folder">Set when the files were found by a built-in cleanup rule.</param>
    Task<IReadOnlyList<FileOutcome>> RecycleAsync(
        IReadOnlyList<PlannedFile> files, CleanupFolder? folder, CancellationToken cancellationToken);

    /// <summary>Deletes files for good. Only for files found by a built-in rule marked permanent.</summary>
    /// <exception cref="ArgumentException">The rule does not allow permanent deletion. Nothing was deleted.</exception>
    Task<IReadOnlyList<FileOutcome>> DeletePermanentlyAsync(
        IReadOnlyList<PlannedFile> files, CleanupFolder folder, CancellationToken cancellationToken);
}
