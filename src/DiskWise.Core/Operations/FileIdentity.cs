namespace DiskWise.Core.Operations;

/// <summary>Tells one exact version of a file apart from every other file, even one with the same name.</summary>
/// <param name="LastWriteTime">In Windows file time units.</param>
public readonly record struct FileIdentity(ulong Volume, UInt128 FileId, long Size, long LastWriteTime)
{
    /// <summary>True for the same file, even if its contents were edited.</summary>
    public bool IsSameFile(FileIdentity other) => Volume == other.Volume && FileId == other.FileId;
}
