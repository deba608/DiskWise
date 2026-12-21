using DiskWise.Windows.Operations;
using DiskWise.Windows.Tests.Scanning;

namespace DiskWise.Windows.Tests.Operations;

public class ProtectedLocationsTests
{
    private static readonly ProtectedLocations Locations = new(
        [@"E:\Win", @"E:\Apps"], @"C:\Users\person");

    [Theory]
    [InlineData(@"C:\Windows\a.txt")]
    [InlineData(@"D:\WINDOWS\System32\a.txt")]
    [InlineData(@"E:\Win\a.txt")]
    [InlineData(@"E:\Apps\Tool\a.txt")]
    [InlineData(@"C:\Program Files\Tool\a.txt")]
    [InlineData(@"C:\Program Files (x86)\Tool\a.txt")]
    [InlineData(@"C:\ProgramData\Tool\a.txt")]
    [InlineData(@"C:\System Volume Information\a.txt")]
    [InlineData(@"D:\$RECYCLE.BIN\S-1\a.txt")]
    [InlineData(@"C:\Recovery\a.txt")]
    [InlineData(@"C:\Boot\a.txt")]
    [InlineData(@"C:\pagefile.sys")]
    [InlineData(@"C:\Users\a.txt")]
    [InlineData(@"C:\Users\person")]
    [InlineData(@"C:\Users\person\NTUSER.DAT")]
    [InlineData(@"C:\Users\other\Documents\a.txt")]
    [InlineData(@"C:\Users\person2\Documents\a.txt")]
    [InlineData(@"C:\Users\person\.SSH\key")]
    [InlineData(@"D:\backup\.gnupg\key")]
    [InlineData(@"C:\Users\person\.aws\credentials")]
    [InlineData(@"C:\Users\person\.azure\a")]
    [InlineData(@"C:\Users\person\.kube\config")]
    [InlineData(@"C:\work\.git\config")]
    [InlineData(@"C:\Users\person\AppData\Local\Tool\a.txt")]
    public void Refuses_protected_places(string path) => Assert.True(Locations.IsProtectedByName(path, null));

    [Theory]
    [InlineData(@"C:\Users\person\Downloads\a.txt")]
    [InlineData(@"C:\Users\person\Documents\Boot\a.txt")]
    [InlineData(@"D:\Windows2\a.txt")]
    [InlineData(@"D:\work\.github\a.txt")]
    [InlineData(@"E:\Windows10 notes\a.txt")]
    public void Allows_ordinary_places(string path) => Assert.False(Locations.IsProtectedByName(path, null));

    [Theory]
    [InlineData(@"C:\Users\person\AppData\Local\Temp\a.txt", false)]
    [InlineData(@"C:\Users\person\AppData\Local\Temp2\a.txt", true)]
    [InlineData(@"C:\Users\person\AppData\Local\Temp\.ssh\a.txt", true)]
    public void A_rule_opens_only_its_own_folder_in_app_data(string path, bool isProtected) =>
        Assert.Equal(isProtected, Locations.IsProtectedByName(path, @"C:\Users\person\AppData\Local\Temp"));

    [Fact]
    public void A_rule_cannot_open_the_windows_folder() =>
        Assert.True(Locations.IsProtectedByName(@"C:\Windows\Temp\a.txt", @"C:\Windows\Temp"));

    [Fact]
    public void Everything_is_protected_when_the_system_folders_are_unknown() =>
        Assert.True(new ProtectedLocations([""], @"C:\Users\person").IsProtectedByName(@"D:\a\b.txt", null));

    [Fact]
    public void Real_system_folders_are_found()
    {
        var real = ProtectedLocations.FromWindows();
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        Assert.True(real.IsProtectedByName($@"{Environment.GetFolderPath(Environment.SpecialFolder.Windows)}\a.txt", null));
        Assert.False(real.IsProtectedByName($@"{profile}\Downloads\a.txt", null));
    }

    [Theory]
    [InlineData(".git")]
    [InlineData(".hg")]
    [InlineData(".svn")]
    public void A_repository_protects_everything_below_it(string marker)
    {
        using var folder = new TestFolder();
        folder.File($@"repo\{marker}\config", 10);
        folder.File(@"repo\deep\a.txt", 10);

        Assert.True(ProtectedLocations.IsInRepository($@"{folder.Path}\repo\deep\a.txt"));
    }

    [Fact]
    public void A_repository_marker_can_be_a_file()
    {
        using var folder = new TestFolder();
        folder.File(@"repo\.git", 10);
        Assert.True(ProtectedLocations.IsInRepository($@"{folder.Path}\repo\a.txt"));
    }

    [Fact]
    public void A_repository_whose_name_ends_in_a_dot_is_not_mistaken_for_its_neighbour()
    {
        using var folder = new TestFolder();
        folder.File(@"repo.\.git", 10);
        folder.File(@"repo\a.txt", 10);

        Assert.True(ProtectedLocations.IsInRepository($@"{folder.Path}\repo.\a.txt"));
        Assert.False(ProtectedLocations.IsInRepository($@"{folder.Path}\repo\a.txt"));
    }
}
