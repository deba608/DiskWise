using System.Diagnostics;
using DiskWise.Core.Shell;

namespace DiskWise.Windows.Shell;

public sealed class ShellActions : IShellActions
{
    public bool ShowInFileExplorer(string path)
    {
        if (!Path.Exists(path))
        {
            return false;
        }

        // File names cannot contain quotes, so the path cannot add other options.
        var explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
        using var process = Process.Start(explorer, $"/select,\"{path}\"");
        return true;
    }

    public void OpenInstalledApps()
    {
        using var process = Process.Start(new ProcessStartInfo("ms-settings:appsfeatures") { UseShellExecute = true });
    }
}
