using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DiskWise.Core.Cleanup;

public sealed record RuleMatch(ImmutableArray<string> Names, int MinimumAgeDays, int MaximumDepth);

public sealed record CleanupRule(
    string Id, int Version, string Name, string Explanation, string Risk, string Action,
    bool SelectedByDefault, string KnownFolder, ImmutableArray<string> RelativePaths,
    RuleMatch Match, ImmutableArray<string> RequiresClosed, string Evidence);

public static class CleanupRuleValidator
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public static bool IsValid(string json)
    {
        try
        {
            return !string.IsNullOrWhiteSpace(json) && JsonSerializer.Deserialize<CleanupRule>(json, Options) is { } rule
                && Approved(rule);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static IReadOnlyList<CleanupRule> LoadBuiltIn()
    {
        using var data = typeof(CleanupRule).Assembly.GetManifestResourceStream("DiskWise.Cleanup.Rules.json")
            ?? throw new InvalidDataException("Cleanup rules are missing.");
        var rules = JsonSerializer.Deserialize<CleanupRule[]>(data, Options);
        if (rules is not { Length: 11 } || rules.Any(r => r is null || !Approved(r))
            || rules.Select(r => r.Id).Distinct().Count() != rules.Length)
        {
            throw new InvalidDataException("The built-in cleanup rules are incomplete or unsafe.");
        }

        return Array.AsReadOnly(rules);
    }

    // An edit to the catalog must never silently expand deletion privileges.
    private static bool Approved(CleanupRule rule)
    {
        if (rule.Version != 1 || string.IsNullOrWhiteSpace(rule.Name)
            || string.IsNullOrWhiteSpace(rule.Explanation) || string.IsNullOrWhiteSpace(rule.Evidence))
        {
            return false;
        }

        bool Matches(string root, string[] paths, string[] names, int days, int depth, string[] closed, bool selected) =>
            rule.KnownFolder == root && rule.RelativePaths.SequenceEqual(paths)
            && rule.Match.Names.SequenceEqual(names) && rule.Match.MinimumAgeDays == days
            && rule.Match.MaximumDepth == depth && rule.RequiresClosed.SequenceEqual(closed)
            && rule.SelectedByDefault == selected && rule.Risk == (selected ? "low" : "review")
            && rule.Action == (root == "Downloads" ? "recycle" : "permanent");

        return rule.Id switch
        {
            "user-temp" => Matches("LocalAppData", ["Temp"],
                ["*"], 3, 64, [], true),
            "crash-dumps" => Matches("LocalAppData", ["CrashDumps"],
                ["*"], 7, 1, [], true),
            "error-reports" => Matches("LocalAppData", ["Microsoft\\Windows\\WER\\ReportArchive", "Microsoft\\Windows\\WER\\ReportQueue"],
                ["*"], 7, 64, [], true),
            "shader-cache" => Matches("LocalAppData", ["D3DSCache"],
                ["*"], 7, 64, [], true),
            "thumbnails" => Matches("LocalAppData", ["Microsoft\\Windows\\Explorer"],
                ["thumbcache_*.db"], 0, 1, [], false),
            "chrome-cache" => Matches("ChromeProfile", ["Cache", "Code Cache", "GPUCache"],
                ["*"], 0, 64, ["chrome"], true),
            "edge-cache" => Matches("EdgeProfile", ["Cache", "Code Cache", "GPUCache"],
                ["*"], 0, 64, ["msedge"], true),
            "firefox-cache" => Matches("FirefoxProfile", ["cache2"],
                ["*"], 0, 64, ["firefox"], true),
            "partial-downloads" => Matches("Downloads", [],
                ["*.crdownload", "*.part", "*.partial", "*.download"], 7, 1, [], false),
            "old-installers" => Matches("Downloads", [],
                ["*.exe", "*.msi", "*.msix", "*.appx"], 30, 1, [], false),
            "recycle-bin" => Matches("RecycleBin", [],
                [], 0, 0, [], false),
            _ => false,
        };
    }
}
