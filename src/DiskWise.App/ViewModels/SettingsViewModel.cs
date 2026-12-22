using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskWise.Core.Shell;

namespace DiskWise.App.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly IAppSettings _settings;
    private readonly Action<AppTheme> _apply;
    private AppTheme _theme;

    public SettingsViewModel(CleanViewModel clean, IAppSettings settings, Action<AppTheme> apply)
    {
        Clean = clean;
        _settings = settings;
        _apply = apply;
        try
        {
            _theme = settings.LoadTheme();
            apply(_theme);
        }
        catch (Exception)
        {
            Status = "Could not read the saved theme. Using the system theme.";
        }
    }

    public CleanViewModel Clean { get; }
    public string Version => $"DiskWise {typeof(SettingsViewModel).Assembly.GetName().Version?.ToString(3)}";
    public AppTheme[] Themes { get; } = Enum.GetValues<AppTheme>();

    [ObservableProperty]
    public partial string Status { get; private set; } = "";

    public AppTheme Theme
    {
        get => _theme;
        set
        {
            if (!SetProperty(ref _theme, value))
            {
                return;
            }

            _apply(value);
            try
            {
                _settings.SaveTheme(value);
                Status = "Theme saved.";
            }
            catch (Exception)
            {
                Status = "The theme changed for this session only. Check your settings folder.";
            }
        }
    }

    [RelayCommand]
    private void OpenLogs()
    {
        try
        {
            _settings.OpenLogs();
            Status = "";
        }
        catch (Exception)
        {
            Status = "Could not open the log folder. Check your folder permissions.";
        }
    }
}
