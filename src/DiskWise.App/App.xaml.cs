using System.Windows;
using DiskWise.Core.Shell;

namespace DiskWise.App;

public partial class App : Application
{
    private ResourceDictionary? _override;
    private AppTheme _preference;

    public App()
    {
        SystemParameters.StaticPropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SystemParameters.HighContrast))
            {
                Dispatcher.InvokeAsync(() => ApplyTheme(_preference));
            }
        };
    }

    internal void ApplyTheme(AppTheme theme)
    {
        _preference = theme;
        var merged = Resources.MergedDictionaries;
        if (_override is not null)
        {
            merged.Remove(_override);
            _override = null;
        }

        // App.xaml follows Windows. High contrast always takes precedence over a fixed palette.
        if (theme != AppTheme.System && !SystemParameters.HighContrast)
        {
            _override = new ResourceDictionary
            {
                Source = new Uri($"pack://application:,,,/PresentationFramework.Fluent;component/Themes/Fluent.{theme}.xaml"),
            };
            merged.Add(_override);
        }
    }
}
