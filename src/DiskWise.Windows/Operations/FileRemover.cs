using System.Runtime.InteropServices;
using DiskWise.Core.Operations;

namespace DiskWise.Windows.Operations;

public sealed class FileRemover : IFileRemover
{
    // File Explorer cannot name a longer path, so the Recycle Bin cannot either.
    private const int LongestShellPath = 259;

    private readonly ProtectedLocations _locations = ProtectedLocations.FromWindows();
    private readonly Action<string>? _afterLastCheck;
    private readonly Action<string>? _afterRecycle;

    public FileRemover()
    {
    }

    /// <param name="afterLastCheck">
    /// Called with the path once the last identity check has passed, just before Windows would act.
    /// Tests use it to change the file at that exact moment.
    /// </param>
    /// <param name="afterRecycle">Called with the path once Windows has recycled something, before any put back.</param>
    internal FileRemover(Action<string> afterLastCheck, Action<string>? afterRecycle = null)
    {
        _afterLastCheck = afterLastCheck;
        _afterRecycle = afterRecycle;
    }

    /// <summary>
    /// A switch to turn recycling off for everyone, kept because recycling depends on Windows behaviour that
    /// DiskWise cannot fully control. When it is off, recycling refuses every file and changes nothing.
    /// </summary>
    public bool IsRecyclingAvailable => true;

    public Task<SkipReason?> EmptyBinAsync(Core.Cleanup.BinInfo approved, CancellationToken token) =>
        Task.Run<SkipReason?>(() =>
        {
            if (approved.Count <= 0 || CleanupEnvironment.QueryBin() != approved || token.IsCancellationRequested)
            {
                return SkipReason.Changed;
            }

            // Windows owns the bin. The separate confirmation covers its entire contents.
            if (SHEmptyRecycleBinW(0, null, 1 | 2 | 4) != 0)
            {
                return SkipReason.Failed;
            }

            return CleanupEnvironment.QueryBin() is { Count: 0 } ? null : SkipReason.Unconfirmed;
        }, CancellationToken.None);

    [DllImport("shell32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int SHEmptyRecycleBinW(nint owner, string? root, uint flags);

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

    public Task<IReadOnlyList<FileOutcome>> RemoveEmptiedFoldersAsync(
        CleanupFolder folder, IReadOnlyList<string> deletedFiles, CancellationToken token) =>
        Task.Run<IReadOnlyList<FileOutcome>>(() =>
        {
            var parents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in deletedFiles)
            {
                for (var path = Path.GetDirectoryName(file); path is not null && folder.Subfolders.ContainsKey(path);
                    path = Path.GetDirectoryName(path))
                {
                    if (!parents.Add(path))
                    {
                        break;
                    }
                }
            }

            var results = new List<FileOutcome>();
            foreach (var path in parents.OrderByDescending(p => p.Length))
            {
                if (token.IsCancellationRequested || !folder.AllowsPermanentDelete
                    || (folder.Browser is { } browser && CleanupEnvironment.Running(browser)))
                {
                    break;
                }

                var reason = RemoveEmpty(path, folder);
                if (reason != SkipReason.NotEmpty)
                {
                    results.Add(new(path, reason));
                }
            }

            return results;
        });

    private SkipReason? RemoveEmpty(string path, CleanupFolder folder)
    {
        var problem = PathRules.Check(path, folder, _locations, out var plain);
        if (problem is not null)
        {
            return problem;
        }

        problem = HeldFolders.TryHold(plain, out var parents);
        using (parents)
        {
            if (problem is not null)
            {
                return problem;
            }

            using var handle = NativeFile.Open(plain, NativeFile.DeleteAccess | NativeFile.ReadAttributes, FileShare.ReadWrite);
            if (handle.IsInvalid || NativeFile.ReadKind(handle) is not { IsFolder: true, IsLink: false, IsOnlineOnly: false }
                || !string.Equals(NativeFile.ReadRealPath(handle), plain, StringComparison.OrdinalIgnoreCase)
                || NativeFile.ReadIdentity(handle) is not { } actual || !actual.IsSameFile(folder.Subfolders[path]))
            {
                return SkipReason.Changed;
            }

            if (ProtectedLocations.IsInRepository(plain + @"\entry"))
            {
                return SkipReason.Protected;
            }

            // Windows checks emptiness atomically on the same handle. Never recurse.
            if (NativeFile.TryDelete(handle) is { } failure)
            {
                return failure;
            }

            handle.Dispose();
            using var left = NativeFile.OpenForChecking(plain);
            return left.IsInvalid && NativeFile.LastProblem() == SkipReason.Missing ? null : SkipReason.Unconfirmed;
        }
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

            if (folder.CreatedBefore is { } cutoff && File.GetCreationTimeUtc(file!.Handle) >= cutoff)
            {
                return SkipReason.Changed;
            }

            if (folder.Browser is { } browser && CleanupEnvironment.Running(browser))
            {
                return SkipReason.InUse;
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

            var recycled = ShellRecycling.TryRecycle(path, chosen =>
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

            // Windows recycles a path, so a file that took this one's place after the last check is recycled instead.
            if (IsInRecycleBin(recycled))
            {
                _afterRecycle?.Invoke(path);
                return PutBack(recycled!, path);
            }

            // Look again by name, because the open handle still gives the old path for a file that was deleted.
            return HasIdentity(path, planned.Identity) ? SkipReason.CannotRecycle : SkipReason.Unconfirmed;
        }
    }

    /// <summary>
    /// Renames the file Windows recycled by mistake back to its place. The rename acts on that exact file and never
    /// replaces anything, unlike the Recycle Bin's own Restore, which overwrites a file that took the name.
    /// Its small restore record stays in the bin, which no longer lists the file.
    /// </summary>
    private static SkipReason PutBack(string recycled, string path)
    {
        using var wrong = NativeFile.Open(recycled, NativeFile.DeleteAccess, FileShare.ReadWrite | FileShare.Delete);
        if (wrong.IsInvalid || NativeFile.ReadIdentity(wrong) is not { } identity)
        {
            return SkipReason.ReplacedAndRecycled;
        }

        return NativeFile.TryRename(wrong, path) is null && HasIdentity(path, identity)
            ? SkipReason.Changed
            : SkipReason.ReplacedAndRecycled;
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
