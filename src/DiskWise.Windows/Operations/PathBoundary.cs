namespace DiskWise.Windows.Operations;

/// <summary>Compares paths by whole folder names. Both must be in the form given by <see cref="ExactPath"/>.</summary>
internal static class PathBoundary
{
    /// <summary>True for the folder itself and everything inside it.</summary>
    public static bool Contains(string root, string candidate) =>
        candidate.Equals(root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase) || IsInside(root, candidate);

    /// <summary>True for everything inside the folder, but not the folder itself.</summary>
    public static bool IsInside(string root, string candidate) =>
        candidate.StartsWith(root.TrimEnd('\\') + '\\', StringComparison.OrdinalIgnoreCase);
}
