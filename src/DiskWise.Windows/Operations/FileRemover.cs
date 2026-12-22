using System.Runtime.InteropServices;
using DiskWise.Core.Operations;

namespace DiskWise.Windows.Operations;

public sealed class FileRemover : IFileRemover
{
    // File Explorer cannot name a longer path, so the Recycle Bin cannot either.
    private const int LongestShellPath = 259;

    private readonly ProtectedLocations _locations = ProtectedLocations.FromWindows();
    private readonly Action<string>? _afterLastCheck;

    public FileRemover()
    {
    }

    /// <param name="afterLastCheck">
    /// Called with the path once the last identity check has passed, just before Windows would act.
    /// Tests use it to change the file at that exact moment.
    /// </param>
    internal FileRemover(Action<string> afterLastCheck) => _afterLastCheck = afterLastCheck;

    /// <summary>
    /// Off, because Windows recycles a path, not the file that was checked. Another program can put a different file
    /// at that path after the last check, and Windows then recycles that one instead. See M4-7 in docs/ROADMAP.md.
    /// The test A_file_swapped_in_after_the_last_check_is_never_recycled must pass before this is turned on.
    /// </summary>
    public bool IsRecyclingAvailable => false;

    public Task<IReadOnlyList<FileOutcome>> RecycleAsync(
        IReadOnlyList<PlannedFile> files, CleanupFolder? folder, CancellationToken cancellationToken)
    {
        if (!IsRecyclingAvailable)
        {
            return Task.FromResult<IReadOnlyList<FileOutcome>>(
                [.. files.Select(f => new FileOutcome(f.Path, SkipReason.RecyclingUnavailable))]);
        }

        var finished = new TaskCompletionSource<IReadOnlyList<FileOutcome>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                finished.SetResult(ForEach(files, file => Recycle(file, folder), cancellationToken));
            }
            catch (Exception problem)
            {
                finished.SetException(problem);
            }
        });

        // The Windows shell needs this kind of thread. Not a background thread, so closing the app lets the file finish.
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return finished.Task;
    }

    public Task<IReadOnlyList<FileOutcome>> DeletePermanentlyAsync(
        IReadOnlyList<PlannedFile> files, CleanupFolder folder, CancellationToken cancellationToken) =>
        folder.AllowsPermanentDelete
            ? Task.Run(() => ForEach(files, file => DeletePermanently(file, folder), cancellationToken), CancellationToken.None)
            : Task.FromException<IReadOnlyList<FileOutcome>>(
                new ArgumentException("This rule does not allow permanent deletion.", nameof(folder)));

    private static IReadOnlyList<FileOutcome> ForEach(
        IReadOnlyList<PlannedFile> files, Func<PlannedFile, SkipReason?> remove, CancellationToken cancellationToken)
    {
        var outcomes = new List<FileOutcome>(files.Count);
        foreach (var file in files)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            SkipReason? problem;
            try
            {
                problem = remove(file);
            }
            catch (Exception failure) when (failure is COMException or IOException or UnauthorizedAccessException)
            {
                // One bad file must not hide what already happened to the others.
                problem = SkipReason.Failed;
            }

            outcomes.Add(new(file.Path, problem));
        }

        return outcomes;
    }

    private SkipReason? DeletePermanently(PlannedFile planned, CleanupFolder folder)
    {
        var problem = CheckedFile.TryOpen(planned.Path, planned.Identity, folder, _locations, out var file);
        using (file)
        {
            // Sharing with nobody means a file that any other program has open is left alone.
            problem ??= file!.TryReopen(NativeFile.DeleteAccess, FileShare.None);
            if (problem is not null)
            {
                return problem;
            }

            problem = NativeFile.TryDelete(file!.Handle);
            if (problem is not null)
            {
                return problem;
            }

            // Windows removes the file when its last handle closes.
            file.Handle.Dispose();
            using var left = NativeFile.OpenForChecking(file.Path);
            return left.IsInvalid && NativeFile.LastProblem() == SkipReason.Missing ? null : SkipReason.Unconfirmed;
        }
    }

    private SkipReason? Recycle(PlannedFile planned, CleanupFolder? folder)
    {
        var problem = CheckedFile.TryOpen(planned.Path, planned.Identity, folder, _locations, out var file);
        using (file)
        {
            if (problem is not null)
            {
                return problem;
            }

            var path = file!.Path;

            // The shell tidies paths, so a name such as "a." would become its neighbour "a".
            if (path.Length > LongestShellPath || Path.GetFullPath(path) != path)
            {
                return SkipReason.CannotRecycle;
            }

            using (var removable = NativeFile.Open(path, NativeFile.DeleteAccess, FileShare.ReadWrite | FileShare.Delete))
            {
                if (removable.IsInvalid)
                {
                    return NativeFile.LastProblem();
                }
            }

            ShellRecycling.TryRecycle(path, chosen =>
            {
                var isPlanned = IsStillPlanned(chosen, path, planned.Identity);
                if (isPlanned)
                {
                    _afterLastCheck?.Invoke(path);
                }

                return isPlanned;
            });

            // The open handle follows the file, so it shows where this exact file ended up.
            var real = NativeFile.ReadRealPath(file.Handle);
            if (IsInRecycleBin(real))
            {
                return null;
            }

            // Look again by name, because the open handle still gives the old path for a file that was deleted.
            return HasIdentity(path, planned.Identity) ? SkipReason.CannotRecycle : SkipReason.Unconfirmed;
        }
    }

    private static bool IsStillPlanned(string chosen, string path, FileIdentity identity) =>
        string.Equals(chosen, path, StringComparison.OrdinalIgnoreCase) && HasIdentity(path, identity);

    private static bool HasIdentity(string path, FileIdentity identity)
    {
        using var now = NativeFile.OpenForChecking(path);
        return !now.IsInvalid && NativeFile.ReadIdentity(now) == identity;
    }

    private static bool IsInRecycleBin(string? path) =>
        path is not null && path.Split('\\') is [_, var top, _, ..]
        && top.Equals("$Recycle.Bin", StringComparison.OrdinalIgnoreCase);
}
