using DiskWise.App.ViewModels;
using DiskWise.Core.Disks;

namespace DiskWise.App.Tests;

public class ShellViewModelTests
{
    private readonly FakeDiskInfoProvider _disks = new(() => new DiskReport([], [], true));
    private readonly SpaceFakes _fakes = new();
    private readonly ShellViewModel _shell;

    public ShellViewModelTests() => _shell = new(new OverviewViewModel(_disks), _fakes.Create());

    [Fact]
    public void Opens_on_overview()
    {
        Assert.Equal("Overview", _shell.CurrentPage.Name);
        Assert.Same(_shell.CurrentPage, _shell.SelectedMainPage);
    }

    [Fact]
    public void Choosing_a_footer_page_clears_the_main_list()
    {
        _shell.SelectedFooterPage = _shell.FooterPages[1];

        Assert.Equal("Settings", _shell.CurrentPage.Name);
        Assert.Null(_shell.SelectedMainPage);
    }

    [Fact]
    public void Choosing_a_main_page_clears_the_footer_list()
    {
        _shell.SelectedFooterPage = _shell.FooterPages[0];
        _shell.SelectedMainPage = _shell.MainPages[2];

        Assert.Equal("Clean", _shell.CurrentPage.Name);
        Assert.Null(_shell.SelectedFooterPage);
    }

    [Fact]
    public void Only_redesigned_pages_draw_their_own_header()
    {
        Assert.Equal(["History", "Settings"],
            _shell.MainPages.Concat(_shell.FooterPages).Where(p => p.OwnHeader).Select(p => p.Name));
    }

    [Theory]
    [InlineData("0", "Overview")]
    [InlineData("3", "Organize")]
    public void Shortcut_opens_the_matching_page(string index, string expected)
    {
        _shell.SelectedFooterPage = _shell.FooterPages[0];

        _shell.OpenMainPageCommand.Execute(index);

        Assert.Equal(expected, _shell.CurrentPage.Name);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("9")]
    [InlineData(null)]
    public void Unknown_shortcut_changes_nothing(string? index)
    {
        _shell.OpenMainPageCommand.Execute(index);

        Assert.Equal("Overview", _shell.CurrentPage.Name);
    }

    [Theory]
    [InlineData(999, true)]
    [InlineData(1000, false)]
    public void Navigation_is_compact_below_1000(double width, bool expected)
    {
        _shell.SetWindowWidth(width);

        Assert.Equal(expected, _shell.IsCompact);
    }

    [Fact]
    public void Refresh_reads_the_drives_again_only_on_overview()
    {
        _shell.RefreshCommand.Execute(null);
        Assert.Equal(1, _disks.Reads);

        _shell.SelectedMainPage = _shell.MainPages[2];
        _shell.RefreshCommand.Execute(null);
        Assert.Equal(1, _disks.Reads);
    }

    [Fact]
    public async Task See_what_uses_space_opens_the_page_with_that_drive()
    {
        var space = (SpaceViewModel)_shell.MainPages[1].Content!;
        await space.LoadCommand.ExecuteAsync(null);
        var overview = (OverviewViewModel)_shell.MainPages[0].Content!;

        overview.OpenSpaceCommand.Execute(new DriveRow(new("D:", "Data", 50, 49)));

        Assert.Equal("Space used", _shell.CurrentPage.Name);
        Assert.Equal("D:", space.SelectedTarget?.DriveName);
        Assert.Empty(_fakes.Scanned);
    }

    [Fact]
    public async Task Refresh_scans_on_space_used()
    {
        await ((SpaceViewModel)_shell.MainPages[1].Content!).LoadCommand.ExecuteAsync(null);
        _shell.SelectedMainPage = _shell.MainPages[1];

        _shell.RefreshCommand.Execute(null);

        Assert.Single(_fakes.Scanned);
    }
}
