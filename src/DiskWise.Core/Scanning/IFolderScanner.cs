namespace DiskWise.Core.Scanning;

public interface IFolderScanner
{
    /// <summary>Measures a folder without opening or changing any file. Cancelling gives no result.</summary>
    Task<ScanResult> ScanAsync(string path, IProgress<ScanProgress>? progress, CancellationToken cancellationToken);
}

public sealed record ScanProgress(long Files, long Folders, long AllocatedSize, string CurrentFolder);

/// <param name="UnreadableFolders">Folders that could not be read, so their size is missing from the totals.</param>
/// <param name="SkippedLinks">Junctions, symbolic links and mount points that were not followed.</param>
/// <param name="IsApproximate">True when the drive reports only logical sizes.</param>
public sealed record ScanResult(
    FolderNode Root,
    IReadOnlyList<BigFile> BiggestFiles,
    IReadOnlyList<FileTypeTotal> FileTypes,
    long UnreadableFolders,
    long OnlineOnlyFiles,
    long OnlineOnlyFolders,
    long SkippedLinks,
    bool IsApproximate);
