namespace DiskWise.Core.Shell;

/// <summary>Opens parts of Windows for the user. It never changes files.</summary>
public interface IShellActions
{
    /// <summary>Returns false when the item no longer exists.</summary>
    bool ShowInFileExplorer(string path);

    void OpenInstalledApps();
}
