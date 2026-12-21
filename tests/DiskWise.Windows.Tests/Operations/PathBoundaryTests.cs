using DiskWise.Windows.Operations;

namespace DiskWise.Windows.Tests.Operations;

public class PathBoundaryTests
{
    [Theory]
    [InlineData(@"C:\Temp", @"c:\temp", true)]
    [InlineData(@"C:\Temp\", @"C:\Temp\a.", true)]
    [InlineData(@"C:\Temp", @"C:\Temp2\file", false)]
    [InlineData(@"C:\", @"C:\file", true)]
    [InlineData(@"C:\Temp", @"C:\Temp ", false)]
    public void Compares_whole_components(string root, string candidate, bool expected) =>
        Assert.Equal(expected, PathBoundary.Contains(root, candidate));
}
