namespace DiskWise.Core.Scanning;

/// <summary>One file or folder, as listed by its parent folder. Nothing is opened to read this.</summary>
/// <param name="Id">Identifies the file on its drive, or null when the drive does not support it.</param>
public readonly record struct FolderEntry(
    string Name,
    long LogicalSize,
    long AllocatedSize,
    FileAttributes Attributes,
    uint ReparseTag,
    UInt128? Id)
{
    // Windows sets this bit on tags that stand for another location, such as junctions.
    private const uint NameSurrogate = 0x20000000;

    private const FileAttributes RecallOnOpen = (FileAttributes)0x40000;
    private const FileAttributes RecallOnDataAccess = (FileAttributes)0x400000;

    public bool IsFolder => (Attributes & FileAttributes.Directory) != 0;

    /// <summary>True for junctions, symbolic links and mount points. OneDrive items are not links.</summary>
    public bool IsLink => (Attributes & FileAttributes.ReparsePoint) != 0 && (ReparseTag & NameSurrogate) != 0;

    public bool IsOnlineOnly =>
        (Attributes & (FileAttributes.Offline | RecallOnOpen | RecallOnDataAccess)) != 0;
}
