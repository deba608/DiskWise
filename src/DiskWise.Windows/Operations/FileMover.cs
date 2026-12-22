using System.Globalization;
using DiskWise.Core.Operations;

namespace DiskWise.Windows.Operations;

public sealed class FileMover : IFileMover
{
    private readonly ProtectedLocations _locations = ProtectedLocations.FromWindows();
    private readonly string _journals;
    private readonly CleanupFolder? _folder;
    private readonly Func<string, string, IMoveJournal> _createJournal;

    public FileMover()
        : this(
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DiskWise", "journal"),
            null)
    {
    }

    /// <param name="folder">Keeps every move inside one folder. Tests need it, because their files are in AppData.</param>
    internal FileMover(string journals, CleanupFolder? folder, Func<string, string, IMoveJournal>? createJournal = null)
    {
        _journals = journals;
        _folder = folder;
        _createJournal = createJournal ?? MoveJournal.Create;
    }

    public Task<MoveRun> MoveAsync(IReadOnlyList<PlannedMove> moves, CancellationToken cancellationToken) => Task.Run(
        () =>
        {
            var time = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            var runId = $"{time}-{Guid.NewGuid().ToString("N")[..8]}";

            IMoveJournal journal;
            try
            {
                journal = _createJournal(_journals, runId);
            }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
            {
                return new MoveRun(runId, [.. moves.Select(m => new FileOutcome(m.File.Path, SkipReason.JournalFailed))]);
            }

            using (journal)
            {
                try
                {
                    journal.Begin(moves.Count);
                }
                catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
                {
                    return new MoveRun(runId, [.. moves.Select(m => new FileOutcome(m.File.Path, SkipReason.JournalFailed))]);
                }

                var outcomes = new List<FileOutcome>(moves.Count);
                foreach (var move in moves.TakeWhile(_ => !cancellationToken.IsCancellationRequested))
                {
                    outcomes.Add(new(
                        move.File.Path, Move(journal, outcomes.Count + 1, move.File, move.Destination, undoes: null)));
                }

                return new MoveRun(runId, outcomes);
            }
        },
        CancellationToken.None);

    public Task<IReadOnlyList<FileOutcome>> UndoAsync(string runId, CancellationToken cancellationToken) => Task.Run(
        () =>
        {
            var outcomes = new List<FileOutcome>();
            var path = MoveJournal.PathOf(_journals, runId);
            if (Path.GetFileName(runId) != runId || !File.Exists(path))
            {
                return (IReadOnlyList<FileOutcome>)outcomes;
            }

            using var journal = MoveJournal.Reopen(path);
            Complete(journal);

            var moves = journal.ReadMoves();
            var undone = moves.Where(m => m is { Undoes: not null, WasMoved: true }).Select(m => m.Undoes!.Value).ToHashSet();
            var nextId = moves.Select(m => m.Id).DefaultIfEmpty().Max() + 1;

            foreach (var move in moves
                .Where(m => m is { Undoes: null, WasMoved: true } && !undone.Contains(m.Id))
                .OrderByDescending(m => m.Id)
                .TakeWhile(_ => !cancellationToken.IsCancellationRequested))
            {
                outcomes.Add(new(
                    move.To, Move(journal, nextId++, new PlannedFile(move.To, move.Identity), move.From, undoes: move.Id)));
            }

            return outcomes;
        },
        CancellationToken.None);

    public Task<IReadOnlyList<RecoveredMove>> RecoverAsync(CancellationToken cancellationToken) => Task.Run(
        () =>
        {
            var recovered = new List<RecoveredMove>();
            if (!Directory.Exists(_journals))
            {
                return (IReadOnlyList<RecoveredMove>)recovered;
            }

            foreach (var path in Directory.EnumerateFiles(_journals, "*.jsonl"))
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    using var journal = MoveJournal.Reopen(path);
                    recovered.AddRange(Complete(journal));
                }
                catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
                {
                    // Another running copy of the app is using it, or it cannot be read now. The next start tries again.
                }
            }

            return recovered;
        },
        cancellationToken);

    /// <summary>Finds out what happened to moves without a result, and writes it down.</summary>
    private static List<RecoveredMove> Complete(MoveJournal journal)
    {
        var recovered = new List<RecoveredMove>();
        foreach (var move in journal.ReadMoves().Where(m => !m.HasResult))
        {
            bool? wasMoved = IsAt(move.To, move.Identity) ? true : IsAt(move.From, move.Identity) ? false : null;
            journal.AddResult(move.Id, wasMoved);
            recovered.Add(new(move.From, move.To, wasMoved));
        }

        return recovered;
    }

    // The user may have edited the file since, so only its number is compared. Undo compares the rest.
    private static bool IsAt(string path, FileIdentity identity)
    {
        if (ExactPath.Parse(path) is not { } plain)
        {
            return false;
        }

        var problem = HeldFolders.TryHold(plain, out var held);
        using (held)
        {
            if (problem is not null)
            {
                return false;
            }

            using var file = NativeFile.OpenForChecking(plain);
            return !file.IsInvalid && NativeFile.ReadKind(file) is { IsFolder: false, IsLink: false, IsOnlineOnly: false }
                && NativeFile.ReadIdentity(file) is { } found && found.IsSameFile(identity);
        }
    }

    private SkipReason? Move(IMoveJournal journal, int id, PlannedFile planned, string destination, int? undoes)
    {
        var problem = CheckedFile.TryOpen(planned.Path, planned.Identity, _folder, _locations, out var file);
        using (file)
        {
            if (problem is not null)
            {
                return problem;
            }

            problem = CheckedDestination.TryOpen(destination, file!.Identity.Volume, _folder, _locations, out var target);
            if (problem == SkipReason.Missing)
            {
                problem = CheckedDestination.TryCreateFolder(destination, _folder, _locations)
                    ?? CheckedDestination.TryOpen(destination, file.Identity.Volume, _folder, _locations, out target);
            }

            using (target)
            {
                problem ??= file.TryReopen(NativeFile.DeleteAccess, FileShare.ReadWrite | FileShare.Delete);
                return problem ?? Move(journal, id, file, target!.Path, undoes);
            }
        }
    }

    private static SkipReason? Move(IMoveJournal journal, int id, CheckedFile file, string destination, int? undoes)
    {
        try
        {
            journal.AddPlanned(id, file.Path, destination, file.Identity, undoes);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return SkipReason.JournalFailed;
        }

        var problem = NativeFile.ReadIdentity(file.Handle) != file.Identity
            || NativeFile.ReadKind(file.Handle) is not { IsOnlineOnly: false, IsLink: false } kind
            || (kind.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0
            ? SkipReason.Changed : NativeFile.TryRename(file.Handle, destination);
        if (problem is null && !IsMoved(file, destination))
        {
            // No result is written, so recovery looks at both paths again.
            return SkipReason.Unconfirmed;
        }

        try
        {
            journal.AddResult(id, problem is null);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            // The plan is already written, so recovery can still work out what happened.
        }

        return problem;
    }

    private static bool IsMoved(CheckedFile file, string destination)
    {
        using var old = NativeFile.OpenForChecking(file.Path);
        return old.IsInvalid && NativeFile.LastProblem() == SkipReason.Missing && IsAt(destination, file.Identity);
    }
}
