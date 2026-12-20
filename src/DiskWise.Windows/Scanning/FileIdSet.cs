namespace DiskWise.Windows.Scanning;

/// <summary>Remembers which files were counted. Split into parts so workers rarely wait for each other.</summary>
internal sealed class FileIdSet
{
    private readonly HashSet<UInt128>[] _parts = [.. Enumerable.Range(0, 64).Select(_ => new HashSet<UInt128>())];

    /// <summary>Returns false when the file was already added.</summary>
    public bool Add(UInt128 id)
    {
        var part = _parts[(int)((uint)id % (uint)_parts.Length)];
        lock (part)
        {
            return part.Add(id);
        }
    }
}
