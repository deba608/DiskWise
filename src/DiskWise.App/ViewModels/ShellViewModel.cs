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

    public ShellViewModel(OverviewViewModel overview, SpaceViewModel space, string windowsDrive,
        CleanViewModel? clean = null, OrganizeViewModel? organize = null, HistoryViewModel? history = null, SettingsViewModel? settings = null)
    {
        var home = new HomeViewModel(overview, space, clean, organize, windowsDrive);
        FooterPages =
        [
            new("History", "History", "\uE81C", "See past cleaning and organizing.", history, true),
            new("Settings", "Settings", "\uE713", "Choose excluded folders and the theme.", settings, true),
        ];

        MainPages =
        [
            new("Home", "Home", "\uE80F", "DiskWise changes nothing until you approve it.", home, true),
            new("Space used", "What's using space", "\uEDA2", "Find your biggest folders, files and apps.", space),
            new("Clean", "Clean", "\uEA99", "Review temporary files and caches before removing them.", clean, true),
            new("Organize", "Organize", "\uE8B7", "Sort a folder by type or month, with preview and undo.", organize, true),
        ];

        _currentPage = MainPages[0];
        if (history is not null && organize is not null)
        {
            history.UndoRequested += run =>
            {
                SelectedMainPage = MainPages[3];
                organize.UndoFromHistory(run);
            };
        }
        _selectedMainPage = _currentPage;
        OpenMainPageCommand = new RelayCommand<string>(OpenMainPage);
        RefreshCommand = new RelayCommand(Refresh);
        CancelScanCommand = new RelayCommand(() =>
        {
            if (CurrentPage.Content is HistoryViewModel past)
            {
                past.RefreshCommand.Cancel();
            }
            else if (CurrentPage.Content is OrganizeViewModel organizer)
            {
                organizer.CancelCommand.Execute(null);
            }
            else if (CurrentPage.Content is CleanViewModel page)
            {
                page.CancelCommand.Execute(null);
            }
            else
            {
                space.CancelCommand.Execute(null);
            }
        });
        if (clean is not null)
        {
            clean.LoadSettings();
            clean.BlockedBy = () => space.RecycleCommand.IsRunning ? "the file has been recycled"
                : organize?.IsScanning == true ? "organizing finishes" : null;
            clean.SettingsRequested += () => SelectedFooterPage = FooterPages[1];
            space.CleanupRunning = () => clean.IsScanning || organize?.IsScanning == true;
            clean.PropertyChanged += (_, _) => space.RecycleCommand.NotifyCanExecuteChanged();
            space.RecycleCommand.PropertyChanged += (_, _) => clean.BlockedChanged();
        }
        if (organize is not null)
        {
            organize.BlockedBy = () => space.RecycleCommand.IsRunning ? "the file has been recycled"
                : clean?.IsScanning != true ? null
                : clean.State == CleanState.Checking ? "the check in Clean finishes" : "cleaning finishes";
            organize.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(organize.IsScanning))
                {
                    space.RecycleCommand.NotifyCanExecuteChanged();
                    clean?.BlockedChanged();
                }
            };
            space.RecycleCommand.PropertyChanged += (_, _) => organize.BlockedChanged();
            if (clean is not null)
            {
                clean.PropertyChanged += (_, _) => organize.BlockedChanged();
            }
        }

        LoadCommand = new RelayCommand(() =>
        {
            overview.LoadCommand.Execute(null);
            space.LoadCommand.Execute(null);
        });
        home.PageRequested += name => SelectedMainPage = MainPages.First(p => p.Name == name);
    }

    public IReadOnlyList<PageItem> MainPages { get; }

    public IReadOnlyList<PageItem> FooterPages { get; }

    public IRelayCommand<string> OpenMainPageCommand { get; }

    public IRelayCommand RefreshCommand { get; }

    public System.Windows.Input.ICommand CancelScanCommand { get; }

    /// <summary>Reads what the pages need when the window opens.</summary>
    public IRelayCommand LoadCommand { get; }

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
                if (value.Content is HistoryViewModel past && !past.RefreshCommand.IsRunning)
                {
                    past.RefreshCommand.Execute(null);
                }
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
        switch (CurrentPage.Content)
        {
            case HistoryViewModel history when !history.RefreshCommand.IsRunning:
                history.RefreshCommand.Execute(null);
                break;
            case OrganizeViewModel organizer when organizer.Idle:
                organizer.PreviewCommand.Execute(null);
                break;
            case CleanViewModel clean when clean.Idle:
                clean.CheckCommand.Execute(null);
                break;
            case HomeViewModel home:
                home.Overview.LoadCommand.Execute(null);
                break;
            case SpaceViewModel space when space.ScanCommand.CanExecute(null):
                space.ScanCommand.Execute(null);
                break;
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
