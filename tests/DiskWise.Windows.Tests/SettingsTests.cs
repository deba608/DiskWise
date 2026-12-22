using DiskWise.Core.Shell;
using DiskWise.Windows.Shell;
using DiskWise.Windows.Tests.Scanning;

namespace DiskWise.Windows.Tests;

public class SettingsTests
{
    [Fact]
    public void Theme_follows_windows_until_changed_and_survives_restart()
    {
        using var folder = new TestFolder();
        var settings = new AppSettings(folder.Path);
        Assert.Equal(AppTheme.System, settings.LoadTheme());
        foreach (var choice in new[] { AppTheme.Light, AppTheme.Dark, AppTheme.System })
        {
            settings.SaveTheme(choice);
            Assert.Equal(choice, new AppSettings(folder.Path).LoadTheme());
        }
    }
}
