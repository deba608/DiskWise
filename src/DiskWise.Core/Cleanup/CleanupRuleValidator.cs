using System.Text.Json;

namespace DiskWise.Core.Cleanup;

/// <summary>Checks rule data before it can be used by cleanup analysis.</summary>
public static class CleanupRuleValidator
{
    public static bool IsValid(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || HasDuplicateProperties(root)
                || !Text(root, "id", out var id) || !id.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-')
                || !root.TryGetProperty("version", out var version) || !version.TryGetInt32(out var number) || number != 1
                || !Text(root, "name", out _) || !Text(root, "explanation", out _)
                || !Text(root, "risk", out var risk) || risk is not ("low" or "review")
                || !Text(root, "action", out var action) || action is not ("recycle" or "permanent")
                || !root.TryGetProperty("selectedByDefault", out var selected)
                || selected.ValueKind is not (JsonValueKind.True or JsonValueKind.False)
                || (selected.GetBoolean() && risk != "low")
                || !Text(root, "knownFolder", out var knownFolder) || knownFolder is not ("LocalAppData" or "Downloads")
                || (knownFolder == "Downloads" && action != "recycle")
                || !Text(root, "evidence", out _))
            {
                return false;
            }

            if (!root.TryGetProperty("relativePaths", out var paths) || paths.ValueKind != JsonValueKind.Array
                || paths.GetArrayLength() == 0 || paths.EnumerateArray().Any(p => p.ValueKind != JsonValueKind.String || !SafeRelativePath(p.GetString()!)))
            {
                return false;
            }

            return root.TryGetProperty("match", out var match) && match.ValueKind == JsonValueKind.Object
                && match.TryGetProperty("names", out var names) && names.ValueKind == JsonValueKind.Array
                && names.GetArrayLength() > 0 && names.EnumerateArray().All(n => n.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(n.GetString()))
                && match.TryGetProperty("minimumAgeDays", out var age) && age.TryGetInt32(out var days) && days >= 0
                && match.TryGetProperty("maximumDepth", out var depth) && depth.TryGetInt32(out var maxDepth) && maxDepth >= 0
                && root.TryGetProperty("requiresClosed", out var closed) && closed.ValueKind == JsonValueKind.Array
                && closed.EnumerateArray().All(n => n.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(n.GetString()));
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or ArgumentNullException)
        {
            return false;
        }
    }

    private static bool HasDuplicateProperties(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            return element.EnumerateArray().Any(HasDuplicateProperties);
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        var names = new HashSet<string>(StringComparer.Ordinal);
        return element.EnumerateObject().Any(property => !names.Add(property.Name) || HasDuplicateProperties(property.Value));
    }

    private static bool Text(JsonElement element, string name, out string value)
    {
        value = "";
        if (!element.TryGetProperty(name, out var property) || property.ValueKind != JsonValueKind.String
            || string.IsNullOrWhiteSpace(property.GetString())) return false;
        value = property.GetString()!;
        return true;
    }

    private static bool SafeRelativePath(string path) => path.Split('\\').All(part =>
        part.Length > 0 && part is not ("." or "..") && !part.Any(c => c < ' ' || "/:*?\"<>|".Contains(c)));
}
