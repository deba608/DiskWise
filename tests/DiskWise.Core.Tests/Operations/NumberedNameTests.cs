using DiskWise.Core.Operations;

namespace DiskWise.Core.Tests.Operations;

public class NumberedNameTests
{
    [Theory]
    [InlineData("a.txt", "a.txt")]
    [InlineData("report.pdf", "report (3).pdf")]
    [InlineData("README", "README (2)")]
    [InlineData(".settings", ".settings (2)")]
    public void Adds_the_first_free_number(string name, string expected)
    {
        string[] taken = ["REPORT.pdf", "report (2).pdf", "readme", ".settings"];
        Assert.Equal(expected, NumberedName.Choose(name, n => taken.Contains(n, StringComparer.OrdinalIgnoreCase)));
    }
}
