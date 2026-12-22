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
    public void Accepts_a_complete_rule() => Assert.True(CleanupRuleValidator.IsValid(Valid));

    [Theory]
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
