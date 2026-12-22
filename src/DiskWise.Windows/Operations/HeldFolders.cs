using DiskWise.Core.Operations;
using DiskWise.Windows.Scanning;
using Microsoft.Win32.SafeHandles;

namespace DiskWise.Windows.Operations;

/// <summary>
/// Keeps every folder above a file open, so none can be renamed or replaced by a link between the check and the action.
/// </summary>
internal sealed class HeldFolders : IDisposable
{
    private readonly List<SafeFileHandle> _folders = [];

    public bool Matches(string path) => _folders.Count > 0
        && string.Equals(NativeFile.ReadRealPath(_folders[^1]), path, StringComparison.OrdinalIgnoreCase);

    public FileIdentity? LastIdentity => _folders.Count == 0 ? null : NativeFile.ReadIdentity(_folders[^1]);

    /// <summary>The drive that holds the last folder, or null when it is unknown.</summary>
    public ulong? Volume => _folders.Count == 0 ? null : NativeFile.ReadIdentity(_folders[^1])?.Volume;

    /// <summary>Returns the problem, or null when every folder is real and is now held.</summary>
    public static SkipReason? TryHold(string filePath, out HeldFolders held)
    {
        held = new HeldFolders();
        for (var end = filePath.IndexOf('\\'); end > 0; end = filePath.IndexOf('\\', end + 1))
        {
            // The first one is the drive itself, which needs its backslash.
            var path = held._folders.Count == 0 ? filePath[..(end + 1)] : filePath[..end];
            var folder = NativeFile.Open(path, NativeMethods.ListDirectory | NativeFile.ReadAttributes, FileShare.ReadWrite);
            if (folder.IsInvalid)
            {
                return NativeFile.LastProblem();
            }

            held._folders.Add(folder);
            switch (NativeFile.ReadKind(folder))
            {
                case null:
                    return SkipReason.Failed;
                case { IsLink: true }:
                    return SkipReason.Link;
                case { IsOnlineOnly: true }:
                    return SkipReason.OnlineOnly;
                case { IsFolder: false }:
                    return SkipReason.Missing;
            }
        }

        return null;
    }

    public void Dispose() => _folders.ForEach(f => f.Dispose());
}
