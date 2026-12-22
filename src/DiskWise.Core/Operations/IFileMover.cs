namespace DiskWise.Core.Operations;

/// <param name="Destination">The full new path. Its folder is created if only that last folder is missing.</param>
public sealed record PlannedMove(PlannedFile File, string Destination);

/// <param name="Id">Used to undo the run later, even after the app was closed.</param>
public sealed record MoveRun(string Id, IReadOnlyList<FileOutcome> Outcomes);

/// <summary>What was found out about a move that was interrupted.</summary>
/// <param name="WasMoved">True or false when known, or null when the file is at neither path.</param>
public sealed record RecoveredMove(string From, string To, bool? WasMoved);

/// <summary>
/// The only way DiskWise moves files. It never overwrites, and writes each move to a journal before making it.
/// Cancelling stops before the next file. The outcomes so far are returned, never thrown away.
/// </summary>
public interface IFileMover
{
    Task<MoveRun> MoveAsync(IReadOnlyList<PlannedMove> moves, CancellationToken cancellationToken);

    /// <summary>Puts back every file of a run that is unchanged and whose old path is free, last one first.</summary>
    Task<IReadOnlyList<FileOutcome>> UndoAsync(string runId, CancellationToken cancellationToken);

    /// <summary>Completes the journal after the app stopped during a move. It moves nothing.</summary>
    Task<IReadOnlyList<RecoveredMove>> RecoverAsync(CancellationToken cancellationToken);
}
