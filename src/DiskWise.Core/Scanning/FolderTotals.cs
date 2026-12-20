namespace DiskWise.Core.Scanning;

public readonly record struct FolderTotals(long AllocatedSize, long LogicalSize, long Files)
{
    public static FolderTotals operator +(FolderTotals left, FolderTotals right) => new(
        left.AllocatedSize + right.AllocatedSize,
        left.LogicalSize + right.LogicalSize,
        left.Files + right.Files);
}
