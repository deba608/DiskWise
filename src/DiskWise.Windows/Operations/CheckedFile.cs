using DiskWise.Core.Operations;
using Microsoft.Win32.SafeHandles;

namespace DiskWise.Windows.Operations;

/// <summary>An open file that passed every safety check. Its folders stay in place until this is disposed.</summary>
internal sealed class CheckedFile : IDisposable
{
    private readonly HeldFolders _folders;

    private CheckedFile(string path, SafeFileHandle handle, FileIdentity identity, HeldFolders folders)
    {
        Path = path;
        Handle = handle;
        Identity = identity;
        _folders = folders;
    }

    /// <summary>In plain form, exactly as Windows reports it apart from upper and lower case.</summary>
    public string Path { get; }

    public SafeFileHandle Handle { get; private set; }

    public FileIdentity Identity { get; }

    /// <summary>Checks a file and opens it. Returns the problem, or null when it is safe to act on.</summary>
    /// <param name="planned">When set, the file must still be exactly this one.</param>
    public static SkipReason? TryOpen(
        string path, FileIdentity? planned, CleanupFolder? folder, ProtectedLocations locations, out CheckedFile? file)
    {
        file = null;
        if (ExactPath.Parse(path) is not { } plain)
        {
            return SkipReason.UnsafePath;
        }

        string? ruleFolder = null;
        if (folder is not null)
        {
            ruleFolder = ExactPath.Parse(folder.Path);
            if (ruleFolder is null)
            {
                return SkipReason.UnsafePath;
            }

            if (!PathBoundary.IsInside(ruleFolder, plain))
            {
                return SkipReason.OutsideRule;
            }
        }

        if (locations.IsProtectedByName(plain, ruleFolder))
        {
            return SkipReason.Protected;
        }

        var problem = HeldFolders.TryHold(plain, out var folders);
        SafeFileHandle? handle = null;
        var identity = default(FileIdentity);
        try
        {
            if (problem is not null)
            {
                return problem;
            }

            if (ProtectedLocations.IsInRepository(plain))
            {
                return SkipReason.Protected;
            }

            handle = NativeFile.OpenForChecking(plain);
            problem = handle.IsInvalid ? NativeFile.LastProblem() : Check(handle, plain, planned, out identity);
            if (problem is null)
            {
                file = new CheckedFile(plain, handle, identity, folders);
            }

            return problem;
        }
        finally
        {
            if (file is null)
            {
                handle?.Dispose();
                folders.Dispose();
            }
        }
    }

    /// <summary>
    /// Opens the same file again with the right to change it, and repeats the checks on the new handle.
    /// Online-only files never get this far.
    /// </summary>
    public SkipReason? TryReopen(uint access, FileShare share)
    {
        // The first handle can stay open: it reads facts only, so it blocks nobody.
        var handle = NativeFile.Open(Path, access | NativeFile.ReadAttributes, share);
        var problem = handle.IsInvalid ? NativeFile.LastProblem() : Check(handle, Path, Identity, out _);
        if (problem is not null)
        {
            handle.Dispose();
            return problem;
        }

        Handle.Dispose();
        Handle = handle;
        return null;
    }

    public void Dispose()
    {
        Handle.Dispose();
        _folders.Dispose();
    }

    private static SkipReason? Check(SafeFileHandle handle, string path, FileIdentity? planned, out FileIdentity identity)
    {
        identity = default;
        switch (NativeFile.ReadKind(handle))
        {
            case null:
                return SkipReason.Failed;
            case { IsLink: true }:
                return SkipReason.Link;
            case { IsFolder: true }:
                return SkipReason.NotAFile;
            case { IsOnlineOnly: true }:
                return SkipReason.OnlineOnly;
        }

        // Catches anything the text cannot show, such as short names and drive letters that stand for a folder.
        if (!string.Equals(NativeFile.ReadRealPath(handle), path, StringComparison.OrdinalIgnoreCase))
        {
            return SkipReason.UnsafePath;
        }

        if (NativeFile.ReadIdentity(handle) is not { } found)
        {
            return SkipReason.Failed;
        }

        identity = found;
        return planned is { } expected && expected != found ? SkipReason.Changed : null;
    }
}
