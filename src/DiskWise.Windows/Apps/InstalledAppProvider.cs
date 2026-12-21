using System.Security;
using DiskWise.Core.Apps;
using Microsoft.Win32;

namespace DiskWise.Windows.Apps;

/// <summary>Reads the list behind "Installed apps". Apps from the Microsoft Store are not in it.</summary>
public sealed class InstalledAppProvider : IInstalledAppProvider
{
    private const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

    public Task<IReadOnlyList<InstalledApp>> ReadAsync(CancellationToken cancellationToken) => Task.Run(
        () =>
        {
            var apps = new HashSet<InstalledApp>();
            Read(RegistryHive.LocalMachine, RegistryView.Registry64, apps, cancellationToken);
            Read(RegistryHive.LocalMachine, RegistryView.Registry32, apps, cancellationToken);
            Read(RegistryHive.CurrentUser, RegistryView.Default, apps, cancellationToken);
            return (IReadOnlyList<InstalledApp>)[.. apps];
        },
        cancellationToken);

    /// <summary>Returns null for entries that Windows does not show either, such as updates.</summary>
    public static InstalledApp? ToApp(Func<string, object?> value)
    {
        var name = (value("DisplayName") as string)?.Trim();
        if (string.IsNullOrEmpty(name) || value("SystemComponent") is 1 || value("ParentKeyName") is string { Length: > 0 })
        {
            return null;
        }

        var publisher = (value("Publisher") as string)?.Trim();
        return new InstalledApp(
            name,
            string.IsNullOrEmpty(publisher) ? null : publisher,
            value("EstimatedSize") is int kilobytes and not 0 ? (uint)kilobytes * 1024L : null);
    }

    private static void Read(
        RegistryHive hive, RegistryView view, HashSet<InstalledApp> apps, CancellationToken cancellationToken)
    {
        using var root = RegistryKey.OpenBaseKey(hive, view);
        using var list = root.OpenSubKey(UninstallKey);

        foreach (var name in list?.GetSubKeyNames() ?? [])
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                using var key = list!.OpenSubKey(name);
                if (key is not null && ToApp(key.GetValue) is { } app)
                {
                    apps.Add(app);
                }
            }
            catch (Exception problem) when (problem is SecurityException or UnauthorizedAccessException or IOException)
            {
                // One protected or just removed entry must not hide the rest.
            }
        }
    }
}
