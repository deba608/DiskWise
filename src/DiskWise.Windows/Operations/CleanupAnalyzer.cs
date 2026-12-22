using System.IO.Enumeration;
using DiskWise.Core.Cleanup;
using DiskWise.Core.Operations;

namespace DiskWise.Windows.Operations;

public sealed class CleanupAnalyzer : ICleanupAnalyzer
{
    private readonly string _local;
    private readonly string _downloads;
    private readonly string _roaming;
    private readonly Func<string, bool> _running;
    private readonly Func<BinInfo?> _query;
    private readonly ProtectedLocations _locations = ProtectedLocations.FromWindows();
    private readonly CleanupFolder? _testDownloads;

    public CleanupAnalyzer() : this(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        CleanupEnvironment.Downloads(), Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        CleanupEnvironment.Running, CleanupEnvironment.QueryBin)
    {
    }

    internal CleanupAnalyzer(string local, string downloads, string roaming, Func<string, bool> running,
        Func<BinInfo?> query, CleanupFolder? testDownloads = null)
    {
        _testDownloads = testDownloads;
        _local = local;
        _downloads = downloads;
        _roaming = roaming;
        _running = running;
        _query = query;
    }

    public bool IsRunning(CleanupRule rule) => rule.RequiresClosed.Any(_running);

    public Task<IReadOnlyList<CleanupGroup>> AnalyzeAsync(
        IReadOnlyList<string> excluded, IProgress<string> progress, CancellationToken token) =>
        Task.Run<IReadOnlyList<CleanupGroup>>(() =>
        {
            var groups = new List<CleanupGroup>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rule in CleanupRuleValidator.LoadBuiltIn())
            {
                token.ThrowIfCancellationRequested();
                progress.Report(rule.Name);
                try
                {
                    groups.Add(Analyze(rule, excluded, seen, token));
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException
                    or InvalidOperationException or System.ComponentModel.Win32Exception)
                {
                    groups.Add(new(rule, [], "Could not check this group. Try again."));
                }
            }

            return groups;
        }, token);

    private CleanupGroup Analyze(CleanupRule rule, IReadOnlyList<string> excluded, HashSet<string> seen, CancellationToken token)
    {
        if (rule.KnownFolder == "RecycleBin")
        {
            var bin = _query();
            return new(rule, [], bin is null ? "Windows could not read the bin." : null, bin);
        }

        if (IsRunning(rule))
        {
            return new(rule, [], $"Close {rule.Name.Split(' ')[0]} to clean this.");
        }

        var items = new List<CleanupItem>();
        var roots = 0;
        var skipped = 0;
        foreach (var root in Roots(rule, token))
        {
            token.ThrowIfCancellationRequested();
            roots++;
            var cutoff = DateTime.UtcNow.AddDays(-rule.Match.MinimumAgeDays);
            var scope = rule.KnownFolder == "Downloads" ? _testDownloads : new CleanupFolder(root, true)
            {
                Browser = rule.RequiresClosed.FirstOrDefault(),
                CreatedBefore = rule.Match.MinimumAgeDays == 0 ? null : cutoff,
            };
            var pending = new Stack<(string Path, int Depth)>();
            pending.Push((root, 1));
            while (pending.TryPop(out var current))
            {
                token.ThrowIfCancellationRequested();
                if (excluded.Any(e => PathBoundary.Contains(e, current.Path)))
                {
                    continue;
                }

                // Downloads can be redirected into a cache or Temp. Personal files always win.
                if (rule.Action == "permanent" && (ExactPath.Parse(_downloads) is not { } downloads
                    || PathBoundary.Contains(downloads, current.Path)))
                {
                    skipped++;
                    continue;
                }

                using var held = Hold(current.Path);
                if (held is null || PathRules.Check(current.Path + @"\entry", scope, _locations, out _) is not null
                    || ProtectedLocations.IsInRepository(current.Path + @"\entry"))
                {
                    skipped++;
                    continue;
                }

                if (current.Depth > 1 && scope is { AllowsPermanentDelete: true } && held.LastIdentity is { } id)
                {
                    scope.Subfolders[current.Path] = id;
                }

                try
                {
                    foreach (var entry in new DirectoryInfo(ExactPath.ForWindows(current.Path)).EnumerateFileSystemInfos())
                    {
                        token.ThrowIfCancellationRequested();
                        var path = Path.Combine(current.Path, entry.Name);
                        if (excluded.Any(e => PathBoundary.Contains(e, path)))
                        {
                            continue;
                        }

                        if ((entry.Attributes & (FileAttributes.ReparsePoint | FileAttributes.Offline | (FileAttributes)0x440000)) != 0)
                        {
                            skipped++;
                            continue;
                        }

                        if (entry is DirectoryInfo)
                        {
                            if (current.Depth < rule.Match.MaximumDepth)
                            {
                                pending.Push((path, current.Depth + 1));
                            }

                            continue;
                        }

                        if (!rule.Match.Names.Any(n => FileSystemName.MatchesSimpleExpression(n, entry.Name, true))
                            || (rule.Match.MinimumAgeDays > 0 && (entry.CreationTimeUtc >= cutoff || entry.LastWriteTimeUtc >= cutoff)))
                        {
                            continue;
                        }

                        var problem = CheckedFile.TryOpen(path, null, scope, _locations, out var file);
                        using (file)
                        {
                            if (problem is not null || file!.Identity.LastWriteTime != entry.LastWriteTimeUtc.ToFileTimeUtc()
                                || (rule.Match.MinimumAgeDays > 0 && File.GetCreationTimeUtc(file.Handle) >= cutoff))
                            {
                                skipped++;
                            }
                            else if (seen.Add(path))
                            {
                                items.Add(new(new(path, file.Identity), scope));
                            }
                        }
                    }
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    skipped++;
                }
            }
        }

        return new(rule, items.AsReadOnly(), roots == 0 ? "No matching location found."
            : skipped > 0 ? $"Skipped {skipped} missing, protected, linked or unavailable items." : null);
    }

    private IEnumerable<string> Roots(CleanupRule rule, CancellationToken token)
    {
        if (rule.KnownFolder == "Downloads")
        {
            if (ExactPath.Parse(_downloads) is { } downloads)
            {
                yield return downloads;
            }

            yield break;
        }

        if (ExactPath.Parse(_local) is null)
        {
            yield break;
        }

        if (rule.KnownFolder == "LocalAppData")
        {
            foreach (var relative in rule.RelativePaths)
            {
                yield return Path.Combine(_local, relative);
            }

            yield break;
        }

        var profiles = rule.KnownFolder switch
        {
            "ChromeProfile" => @"Google\Chrome\User Data",
            "EdgeProfile" => @"Microsoft\Edge\User Data",
            "FirefoxProfile" => @"Mozilla\Firefox\Profiles",
            _ => throw new InvalidDataException(),
        };
        var parent = Path.Combine(_local, profiles);
        using var held = Hold(parent);
        if (held is null)
        {
            yield break;
        }

        foreach (var profile in new DirectoryInfo(ExactPath.ForWindows(parent)).EnumerateDirectories())
        {
            token.ThrowIfCancellationRequested();
            var root = Path.Combine(parent, profile.Name);
            var firefox = rule.KnownFolder == "FirefoxProfile";
            if (firefox && ExactPath.Parse(_roaming) is null)
            {
                continue;
            }

            var markerRoot = firefox ? Path.Combine(_roaming, profiles, profile.Name) : root;
            using var folder = Hold(markerRoot);
            if (folder is null)
            {
                continue;
            }

            using var marker = NativeFile.OpenForChecking(Path.Combine(markerRoot, firefox ? "prefs.js" : "Preferences"));
            if (marker.IsInvalid || NativeFile.ReadKind(marker) is not { IsFolder: false, IsLink: false, IsOnlineOnly: false })
            {
                continue;
            }

            foreach (var relative in rule.RelativePaths)
            {
                yield return Path.Combine(root, relative);
            }
        }
    }

    private static HeldFolders? Hold(string path)
    {
        if (HeldFolders.TryHold(path + @"\entry", out var held) is null && held.Matches(path))
        {
            return held;
        }

        held.Dispose();
        return null;
    }
}
