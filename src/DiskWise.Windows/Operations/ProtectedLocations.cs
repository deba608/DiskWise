using System.Runtime.InteropServices;
using DiskWise.Windows.Scanning;

namespace DiskWise.Windows.Operations;

/// <summary>The places where nothing may be changed. See "Protected locations" in docs/SAFETY.md.</summary>
internal sealed class ProtectedLocations
{
    // Protected at the start of any drive, because a second Windows can be installed on another one.
    private static readonly HashSet<string> TopFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Windows", "Program Files", "Program Files (x86)", "ProgramData",
        "System Volume Information", "$Recycle.Bin", "Recovery", "Boot",
    };

    private static readonly HashSet<string> PrivateFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        ".ssh", ".gnupg", ".aws", ".azure", ".kube", ".git", ".hg", ".svn",
    };

    private static readonly string[] RepositoryMarkers = [".git", ".hg", ".svn"];

    private readonly IReadOnlyList<string> _systemFolders;
    private readonly string _ownProfile;
    private readonly string _allProfiles;
    private readonly bool _isKnown;

    public ProtectedLocations(IReadOnlyList<string> systemFolders, string ownProfile)
    {
        _systemFolders = systemFolders;
        _ownProfile = ownProfile;
        _allProfiles = Path.GetDirectoryName(ownProfile) ?? "";

        // A missing folder means its contents cannot be recognised, so everything is refused.
        _isKnown = systemFolders.All(f => f.Length > 0) && _allProfiles.Length > 0;
    }

    public static ProtectedLocations FromWindows() => new(
        [
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        ],
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    /// <param name="path">In the form given by <see cref="ExactPath"/>.</param>
    /// <param name="ruleFolder">A folder named by a built-in cleanup rule. It is the only way into AppData.</param>
    public bool IsProtectedByName(string path, string? ruleFolder)
    {
        var names = path.Split('\\');

        // names[0] is the drive, so two names is a file directly on the drive, such as pagefile.sys.
        return !_isKnown
            || names.Length <= 2
            || TopFolders.Contains(names[1])
            || names.Any(PrivateFolders.Contains)
            || _systemFolders.Any(f => PathBoundary.Contains(f, path))
            || IsProtectedProfilePath(path)
            || (names.Contains("AppData", StringComparer.OrdinalIgnoreCase)
                && (ruleFolder is null || !PathBoundary.IsInside(ruleFolder, path)));
    }

    /// <summary>True when any folder above the file is a repository, or when that cannot be checked.</summary>
    public static bool IsInRepository(string path)
    {
        for (var end = path.LastIndexOf('\\'); end > 0; end = path.LastIndexOf('\\', end - 1))
        {
            foreach (var marker in RepositoryMarkers)
            {
                using var found = NativeFile.OpenForChecking($@"{path[..end]}\{marker}");
                if (!found.IsInvalid
                    || Marshal.GetLastPInvokeError() is not (NativeMethods.FileNotFound or NativeMethods.PathNotFound))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool IsProtectedProfilePath(string path)
    {
        if (!PathBoundary.Contains(_allProfiles, path))
        {
            return false;
        }

        // Files directly in the profile include the user's Windows settings, such as NTUSER.DAT.
        return !PathBoundary.IsInside(_ownProfile, path)
            || path.IndexOf('\\', _ownProfile.Length + 1) < 0;
    }
}
