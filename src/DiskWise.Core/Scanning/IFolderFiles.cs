namespace DiskWise.Core.Scanning;

/// <summary>Lists the files directly inside one folder. A scan keeps only folder totals, so this reads them again.</summary>
public interface IFolderFiles
{
    Task<FolderFiles> ListAsync(string path, CancellationToken cancellationToken);
}

/// <param name="IsComplete">False when some or all files could not be listed.</param>
public sealed record FolderFiles(IReadOnlyList<FolderEntry> Files, bool IsComplete);
