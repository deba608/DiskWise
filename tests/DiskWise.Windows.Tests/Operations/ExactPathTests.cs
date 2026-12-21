using DiskWise.Windows.Operations;

namespace DiskWise.Windows.Tests.Operations;

public class ExactPathTests
{
    [Theory]
    [InlineData(@"C:\Temp\a.txt", @"C:\Temp\a.txt")]
    [InlineData(@"\\?\C:\Temp\a.txt", @"C:\Temp\a.txt")]
    [InlineData(@"c:\Temp\a.", @"C:\Temp\a.")]
    [InlineData(@"C:\Temp\a ", @"C:\Temp\a ")]
    public void Gives_every_form_of_a_path_the_same_plain_form(string path, string expected) =>
        Assert.Equal(expected, ExactPath.Parse(path));

    [Theory]
    [InlineData("")]
    [InlineData("a.txt")]
    [InlineData(@"C:a.txt")]
    [InlineData(@"\Temp\a.txt")]
    [InlineData(@"\\server\share\a.txt")]
    [InlineData(@"\\?\UNC\server\share\a.txt")]
    [InlineData(@"\\.\C:\Temp\a.txt")]
    [InlineData(@"\\?\Volume{00000000-0000-0000-0000-000000000000}\a.txt")]
    [InlineData(@"C:\Temp\..\Windows\a.txt")]
    [InlineData(@"C:\Temp\.\a.txt")]
    [InlineData(@"C:\Temp\\a.txt")]
    [InlineData(@"C:\Temp\")]
    [InlineData(@"C:\Temp/a.txt")]
    [InlineData(@"C:\Temp\a.txt:stream")]
    [InlineData(@"C:\Temp\*.txt")]
    [InlineData("C:\\Temp\\a\0.txt")]
    public void Refuses_paths_with_more_than_one_meaning(string path) => Assert.Null(ExactPath.Parse(path));
}
