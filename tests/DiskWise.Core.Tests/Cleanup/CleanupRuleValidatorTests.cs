using DiskWise.Core.Cleanup;

namespace DiskWise.Core.Tests.Cleanup;

public class CleanupRuleValidatorTests
{
    private const string Valid = """
        {"id":"crash-dumps","version":1,"name":"App crash files","explanation":"Crash files.",
         "risk":"low","action":"permanent","selectedByDefault":true,"knownFolder":"LocalAppData",
         "relativePaths":["CrashDumps"],"match":{"names":["*"],"minimumAgeDays":7,"maximumDepth":1},
         "requiresClosed":[],"evidence":"Official documentation"}
        """;

    [Fact]
    public void Loads_the_complete_catalog()
    {
        var rules = CleanupRuleValidator.LoadBuiltIn();
        Assert.Equal(11, rules.Count);
        Assert.All(rules.Where(r => r.SelectedByDefault), r => Assert.Equal("low", r.Risk));
        Assert.All(rules.Where(r => r.KnownFolder == "Downloads"), r => Assert.Equal("recycle", r.Action));
    }

    [Fact]
    public void Accepts_a_complete_rule() => Assert.True(CleanupRuleValidator.IsValid(Valid));

    [Theory]
    [InlineData("CrashDumps", "Documents")]
    [InlineData("crash-dumps", "custom")]
    [InlineData("minimumAgeDays\":7", "minimumAgeDays\":0")]
    [InlineData("\"*\"", "\"../*\"")]
    [InlineData("\"CrashDumps\"", "\"..\\\\Windows\"")]
    [InlineData("\"CrashDumps\"", "\"C:\\\\Windows\"")]
    [InlineData("\"low\"", "\"review\"")]
    [InlineData("\"LocalAppData\"", "\"Downloads\"")]
    [InlineData("\"version\":1", "\"version\":2")]
    public void Rejects_unsafe_rules(string before, string after) =>
        Assert.False(CleanupRuleValidator.IsValid(Valid.Replace(before, after, StringComparison.Ordinal)));

    [Fact]
    public void Rejects_invalid_json() => Assert.False(CleanupRuleValidator.IsValid("{"));

    [Fact]
    public void Rejects_duplicate_properties() =>
        Assert.False(CleanupRuleValidator.IsValid(Valid.Replace("\"version\":1", "\"version\":2,\"version\":1", StringComparison.Ordinal)));
}
