using System.Globalization;
using DiskWise.Core.Operations;

namespace DiskWise.Windows.Operations;

public sealed class OrganizePlanner : IOrganizePlanner
{
    private readonly CleanupFolder? _scope;
    private readonly ProtectedLocations _locations = ProtectedLocations.FromWindows();

    public OrganizePlanner()
    {
    }

    internal OrganizePlanner(CleanupFolder scope) => _scope = scope;

    public string Downloads => CleanupEnvironment.Downloads();
    public string Desktop => Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

    public Task<OrganizationPlan> PreviewAsync(string folder, OrganizeBy by, CancellationToken token) =>
        Task.Run(() => Preview(folder, by, token), token);

    private OrganizationPlan Preview(string folder, OrganizeBy by, CancellationToken token)
    {
        if (ExactPath.Parse(folder) is not { } root)
        {
            return new([], SkipReason.UnsafePath);
        }

        var probe = Path.Combine(root, "entry");
        if (PathRules.Check(probe, _scope, _locations, out _) is { } refused)
        {
            return new([], refused);
        }

        var problem = HeldFolders.TryHold(probe, out var held);
        using (held)
        {
            if (problem is not null || !held.Matches(root))
            {
                return new([], problem ?? SkipReason.UnsafePath);
            }

            if (ProtectedLocations.IsInRepository(probe))
            {
                return new([], SkipReason.Protected);
            }

            var rows = new List<OrganizeRow>();
            var reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (var entry in new DirectoryInfo(ExactPath.ForWindows(root)).EnumerateFileSystemInfos())
                {
                    token.ThrowIfCancellationRequested();
                    rows.Add(Plan(root, entry, by, reserved, token));
                }
            }
            catch (UnauthorizedAccessException)
            {
                return new([], SkipReason.AccessDenied);
            }
            catch (IOException)
            {
                return new([], SkipReason.Failed);
            }

            return new(rows.OrderByDescending(r => r.Move is not null).ThenBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToArray());
        }
    }

    private OrganizeRow Plan(string root, FileSystemInfo entry, OrganizeBy by, HashSet<string> reserved, CancellationToken token)
    {
        var name = entry.Name;
        if ((entry.Attributes & FileAttributes.ReparsePoint) != 0)
        {
            return new(name, null, "Link");
        }

        if (entry is DirectoryInfo)
        {
            return new(name, null, "Folder");
        }

        if ((entry.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0
            || name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase))
        {
            return new(name, null, "Hidden or system file");
        }

        var extension = entry.Extension.ToLowerInvariant();
        var category = extension switch
        {
            ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp" or ".webp" or ".heic" or ".svg" or ".tif" or ".tiff" => "Images",
            ".mp4" or ".mkv" or ".mov" or ".avi" or ".wmv" or ".webm" or ".m4v" => "Videos",
            ".mp3" or ".wav" or ".flac" or ".m4a" or ".aac" or ".ogg" or ".wma" => "Music",
            ".pdf" or ".doc" or ".docx" or ".xls" or ".xlsx" or ".ppt" or ".pptx" or ".txt" or ".rtf"
                or ".csv" or ".odt" or ".ods" or ".epub" => "Documents",
            ".zip" or ".rar" or ".7z" or ".tar" or ".gz" => "Archives",
            ".exe" or ".msi" or ".msix" or ".appx" => "Installers",
            _ => null,
        };
        if (category is null)
        {
            return new(name, null, extension switch
            {
                ".lnk" or ".url" => "Shortcut",
                ".crdownload" or ".part" or ".partial" or ".download" => "Unfinished download",
                _ => "Unrecognized type",
            });
        }

        var source = Path.Combine(root, name);
        var problem = CheckedFile.TryOpen(source, null, _scope, _locations, out var file);
        using (file)
        {
            if (problem is not null)
            {
                return new(name, null, "", problem);
            }

            if (by == OrganizeBy.Month)
            {
                if (MonthFolder(file!.Identity.LastWriteTime) is not { } month)
                {
                    return new(name, null, "No usable date");
                }

                category = month;
            }

            var parent = Path.Combine(root, category);
            using var directory = NativeFile.OpenForChecking(parent);
            if (directory.IsInvalid)
            {
                if (NativeFile.LastProblem() != SkipReason.Missing)
                {
                    return new(name, null, "Cannot read destination");
                }
            }
            else if (NativeFile.ReadKind(directory) is not { IsFolder: true, IsLink: false, IsOnlineOnly: false }
                || !string.Equals(NativeFile.ReadRealPath(directory), parent, StringComparison.OrdinalIgnoreCase))
            {
                return new(name, null, "Unsafe destination");
            }

            var choice = NumberedName.Choose(name, candidate =>
            {
                token.ThrowIfCancellationRequested();
                var path = Path.Combine(parent, candidate);
                if (reserved.Contains(path))
                {
                    return true;
                }

                if (!directory.IsInvalid)
                {
                    problem = CheckedDestination.TryOpen(path, file!.Identity.Volume, _scope, _locations, out var destination);
                    destination?.Dispose();
                    return problem == SkipReason.DestinationExists;
                }

                return false;
            });
            if (problem is not null || choice.Length > 255)
            {
                return new(name, null, "Cannot use destination", problem);
            }

            var target = Path.Combine(parent, choice);
            reserved.Add(target);
            return new(name, new(new(source, file!.Identity), target), choice == name ? "" : "Name exists");
        }
    }

    // Copied or extracted files can carry an empty or damaged date, which would create a misleading folder.
    private static string? MonthFolder(long lastWriteTime)
    {
        if (lastWriteTime <= 0 || lastWriteTime > DateTime.MaxValue.AddDays(-2).ToFileTimeUtc())
        {
            return null;
        }

        var modified = DateTime.FromFileTime(lastWriteTime);
        return modified.Year < 1980 ? null : modified.ToString("yyyy-MM", CultureInfo.InvariantCulture);
    }
}
