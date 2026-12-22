namespace DiskWise.Core.Shell;

public enum AppTheme { System, Light, Dark }

public interface IAppSettings
{
    AppTheme LoadTheme();
    void SaveTheme(AppTheme theme);
    void OpenLogs();
}
