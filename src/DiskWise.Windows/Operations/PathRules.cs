using DiskWise.Core.Operations;

namespace DiskWise.Windows.Operations;

/// <summary>The checks that need only the text of a path. Passing them is not enough to act.</summary>
internal static class PathRules
{
    /// <param name="plain">The path in the form given by <see cref="ExactPath"/>, or empty when it was refused.</param>
    public static SkipReason? Check(string path, CleanupFolder? folder, ProtectedLocations locations, out string plain)
    {
        plain = "";
        if (ExactPath.Parse(path) is not { } parsed)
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

            if (!PathBoundary.IsInside(ruleFolder, parsed))
            {
                return SkipReason.OutsideRule;
            }
        }

        if (locations.IsProtectedByName(parsed, ruleFolder))
        {
            return SkipReason.Protected;
        }

        plain = parsed;
        return null;
    }
}
