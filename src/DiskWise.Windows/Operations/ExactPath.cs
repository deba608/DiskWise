namespace DiskWise.Windows.Operations;

/// <summary>
/// Reads paths without letting Windows tidy them. Windows drops a dot or space at the end of a name,
/// so a tidied path can point to a different file.
/// </summary>
internal static class ExactPath
{
    private const string Prefix = @"\\?\";

    /// <summary>Returns the path as "C:\folder\name", or null when it could mean more than one thing.</summary>
    public static string? Parse(string path)
    {
        var plain = path.StartsWith(Prefix, StringComparison.Ordinal) ? path[Prefix.Length..] : path;
        if (plain.Length < 4 || !char.IsAsciiLetter(plain[0]) || plain[1] != ':' || plain[2] != '\\')
        {
            return null;
        }

        var names = plain[3..].Split('\\');
        return names.All(IsName) ? $"{char.ToUpperInvariant(plain[0])}{plain[1..]}" : null;
    }

    /// <summary>The form that makes Windows use the path exactly as written, and allows long paths.</summary>
    public static string ForWindows(string plain) => Prefix + plain;

    private static bool IsName(string name) =>
        name.Length > 0 && name is not "." and not ".." && !name.Any(c => c < ' ' || "/:*?\"<>|".Contains(c));
}
