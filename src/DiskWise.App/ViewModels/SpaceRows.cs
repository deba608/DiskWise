using DiskWise.Core;
using DiskWise.Core.Apps;
using DiskWise.Core.Scanning;

namespace DiskWise.App.ViewModels;

/// <summary>A question the user must answer before a file is changed.</summary>
/// <param name="Action">The label of the button that goes ahead. It says what happens.</param>
/// <param name="Permanent">True when any file will be deleted without a way back.</param>
public sealed record Confirmation(string Question, string Details, string Action, bool Permanent = false);

/// <summary>A drive or folder that can be scanned.</summary>
public sealed record ScanTarget(string Label, string Path, string? DriveName)
{
    public override string ToString() => Label;
}

/// <summary>What the last scan of a drive found directly in its root, biggest first.</summary>
public sealed record DriveScan(string DriveName, DateTime Time, IReadOnlyList<(string Name, long Size)> Biggest);

public sealed record Breadcrumb(string Label, FolderNode Folder);

/// <summary>The biggest rows of a folder, and the size of everything else in it.</summary>
public sealed record TreemapData(IReadOnlyList<SpaceRow> Rows, long RestSize)
{
    public static TreemapData Empty { get; } = new([], 0);
}

// Labels in these rows are made when shown. A folder can hold 100,000 files, and only a few are on screen.

/// <summary>One folder or file in the open folder.</summary>
public sealed class SpaceRow(string name, string path, long size, double share, FolderNode? folder)
{
    public string Name => name;

    public string Path => path;

    /// <summary>The path of a file, or null for a folder.</summary>
    public string? FilePath => folder is null ? path : null;

    public long Size => size;

    public FolderNode? Folder => folder;

    public string Icon => folder is null ? "\uE8A5" : "\uE8B7";

    public string SizeLabel => folder is { IsReadable: false } && size == 0 ? SizeText.NotAvailable : SizeText.Format(size);

    public string ShareLabel => ShareText.Format(share);

    /// <summary>A warning for the big files that Windows keeps in the root of a drive, or null.</summary>
    public string? Hint => folder is null && path.Length == name.Length + 3 && path[1] == ':'
        && name.ToUpperInvariant() is "PAGEFILE.SYS" or "HIBERFIL.SYS" or "SWAPFILE.SYS"
        ? "Windows manages this file. Leave it alone." : null;

    // Read aloud by screen readers.
    public override string ToString() => $"{Name}, {(folder is null ? "file" : "folder")}, {SizeLabel}, {ShareLabel}"
        + (Hint is null ? "" : ". " + Hint);
}

public sealed class BigFileRow(BigFile file)
{
    public string Name => System.IO.Path.GetFileName(file.Path);

    public string Folder => file.Path[..file.Path.LastIndexOf('\\')];

    public string Path => file.Path;

    public string SizeLabel => SizeText.Format(file.AllocatedSize);

    public override string ToString() => $"{Name}, {SizeLabel}, in {Folder}";
}

public sealed class FileTypeRow(FileTypeTotal type, long total)
{
    public string Name => type.Extension.Length == 0 ? "No extension" : type.Extension;

    public string FilesLabel => $"{type.Files:N0}";

    public string SizeLabel => SizeText.Format(type.AllocatedSize);

    public string ShareLabel => ShareText.Format(total > 0 ? (double)type.AllocatedSize / total : 0);

    public override string ToString() => $"{Name}, {SizeLabel}, {ShareLabel}, {FilesLabel} files";
}

public sealed class AppRow(InstalledApp app)
{
    public string Name => app.Name;

    public string Publisher => app.Publisher ?? "";

    public string SizeLabel => SizeText.Format(app.EstimatedSize);

    public override string ToString() => $"{Name}, {SizeLabel}";
}

internal static class ShareText
{
    public static string Format(double share) => share is > 0 and < 0.01 ? "<1%" : $"{Math.Min(share, 1) * 100:N0}%";
}
