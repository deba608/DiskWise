namespace DiskWise.Core.Scanning;

public sealed record BigFile(string Path, long AllocatedSize, long LogicalSize);

/// <param name="Extension">Lower case with its dot, or empty for files without one.</param>
public sealed record FileTypeTotal(string Extension, long AllocatedSize, long Files);

/// <summary>Keeps the biggest files and the totals per type. Each worker uses its own.</summary>
public sealed class FileStatistics
{
    private readonly int _biggestCount;
    private readonly PriorityQueue<(FolderNode Folder, string Name, long LogicalSize), long> _biggest = new();
    private readonly Dictionary<string, (long Size, long Files)> _types = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, (long Size, long Files)>.AlternateLookup<ReadOnlySpan<char>> _typesBySpan;

    public FileStatistics(int biggestCount)
    {
        _biggestCount = biggestCount;
        _typesBySpan = _types.GetAlternateLookup<ReadOnlySpan<char>>();
    }

    public void Add(FolderNode folder, in FolderEntry file)
    {
        AddBiggest((folder, file.Name, file.LogicalSize), file.AllocatedSize);

        var extension = Path.GetExtension(file.Name.AsSpan());
        _typesBySpan.TryGetValue(extension, out var total);
        _typesBySpan[extension] = (total.Size + file.AllocatedSize, total.Files + 1);
    }

    public void Combine(FileStatistics other)
    {
        foreach (var (file, size) in other._biggest.UnorderedItems)
        {
            AddBiggest(file, size);
        }

        foreach (var (extension, total) in other._types)
        {
            _types.TryGetValue(extension, out var current);
            _types[extension] = (current.Size + total.Size, current.Files + total.Files);
        }
    }

    public IReadOnlyList<BigFile> BiggestFiles() =>
        [.. _biggest.UnorderedItems
            .OrderByDescending(f => f.Priority)
            .Select(f => new BigFile(
                $@"{f.Element.Folder.Path.TrimEnd('\\')}\{f.Element.Name}", f.Priority, f.Element.LogicalSize))];

    public IReadOnlyList<FileTypeTotal> FileTypes() =>
        [.. _types
            .Select(t => new FileTypeTotal(t.Key.ToLowerInvariant(), t.Value.Size, t.Value.Files))
            .OrderByDescending(t => t.AllocatedSize)];

    private void AddBiggest((FolderNode Folder, string Name, long LogicalSize) file, long size)
    {
        if (_biggest.Count < _biggestCount)
        {
            _biggest.Enqueue(file, size);
        }
        else if (_biggest.TryPeek(out _, out var smallest) && size > smallest)
        {
            _biggest.DequeueEnqueue(file, size);
        }
    }
}
