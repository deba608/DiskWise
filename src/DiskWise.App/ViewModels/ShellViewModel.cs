using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DiskWise.App.ViewModels;

/// <summary>State of the main window: which page is open and how wide the navigation is.</summary>
public sealed class ShellViewModel : ObservableObject
{
    private const double CompactBelowWidth = 1000;

    private PageItem? _selectedMainPage;
    private PageItem? _selectedFooterPage;
    private PageItem _currentPage;
    private bool _isCompact;

    public ShellViewModel(OverviewViewModel overview)
    {
        MainPages =
        [
            new("Overview", "Overview", "\uE80F", "DiskWise changes nothing until you approve it.", overview),
            new("Space used", "What's using space", "\uEDA2", "Find your biggest folders, files and apps."),
            new("Clean", "Clean", "\uEA99", "Review temporary files and caches before removing them."),
            new("Organize", "Organize", "\uE8B7", "Sort a folder by file type, with preview and undo."),
        ];

        _currentPage = MainPages[0];
        _selectedMainPage = _currentPage;
        OpenMainPageCommand = new RelayCommand<string>(OpenMainPage);
        RefreshCommand = new RelayCommand(Refresh);
    }

    public IReadOnlyList<PageItem> MainPages { get; }

    public IReadOnlyList<PageItem> FooterPages { get; } =
    [
        new("History", "History", "\uE81C", "See past cleaning and organizing."),
        new("Settings", "Settings", "\uE713", "Choose excluded folders and the theme."),
    ];

    public IRelayCommand<string> OpenMainPageCommand { get; }

    public IRelayCommand RefreshCommand { get; }

    public PageItem CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }

    // The navigation is two lists, so choosing in one must clear the other.
    public PageItem? SelectedMainPage
    {
        get => _selectedMainPage;
        set
        {
            if (SetProperty(ref _selectedMainPage, value) && value is not null)
            {
                SelectedFooterPage = null;
                CurrentPage = value;
            }
        }
    }

    public PageItem? SelectedFooterPage
    {
        get => _selectedFooterPage;
        set
        {
            if (SetProperty(ref _selectedFooterPage, value) && value is not null)
            {
                SelectedMainPage = null;
                CurrentPage = value;
            }
        }
    }

    public bool IsCompact
    {
        get => _isCompact;
        private set => SetProperty(ref _isCompact, value);
    }

    public void SetWindowWidth(double width) => IsCompact = width < CompactBelowWidth;

    private void Refresh()
    {
        if (CurrentPage.Content is OverviewViewModel overview)
        {
            overview.LoadCommand.Execute(null);
        }
    }

    private void OpenMainPage(string? index)
    {
        if (int.TryParse(index, out var position) && position >= 0 && position < MainPages.Count)
        {
            SelectedMainPage = MainPages[position];
        }
    }
}
