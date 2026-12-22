using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using DiskWise.Core.Shell;

namespace DiskWise.Windows.Shell;

public sealed class AppSettings : IAppSettings
{
    private readonly string _root;
    private string SettingsFile => Path.Combine(_root, "settings.json");

    private sealed record Preferences([property: JsonConverter(typeof(JsonStringEnumConverter<AppTheme>))] AppTheme Theme);

    public AppSettings() : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DiskWise"))
    {
    }

    internal AppSettings(string root) => _root = root;

    public AppTheme LoadTheme()
    {
        try
        {
            var data = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(SettingsFile));
            return data is not null && Enum.IsDefined(data.Theme) ? data.Theme : throw new InvalidDataException();
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            return AppTheme.System;
        }
    }

    public void SaveTheme(AppTheme theme)
    {
        Directory.CreateDirectory(_root);
        var temp = SettingsFile + "." + Guid.NewGuid().ToString("N");
        using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, new Preferences(theme));
            stream.Flush(true);
        }

        File.Move(temp, SettingsFile, overwrite: true);
    }

    public void OpenLogs()
    {
        var logs = Directory.CreateDirectory(Path.Combine(_root, "logs"));
        using var process = Process.Start(new ProcessStartInfo(logs.FullName) { UseShellExecute = true });
    }
}
