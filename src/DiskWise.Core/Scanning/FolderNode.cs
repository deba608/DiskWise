namespace DiskWise.Core.Scanning;

/// <summary>A scanned folder. Files are not kept here, only their totals.</summary>
public sealed class FolderNode(string name, FolderNode? parent)
{
    private FolderNode[] _children = [];

    /// <summary>The folder name, or the full path for the folder where the scan started.</summary>
    public string Name { get; } = name;

    public FolderNode? Parent { get; } = parent;

    /// <summary>Folders directly inside this one. Biggest first once totals are added up.</summary>
    public IReadOnlyList<FolderNode> Children => _children;

    /// <summary>Only the files in this folder until <see cref="AddUpTotals"/>, then everything below it too.</summary>
    public FolderTotals Totals { get; private set; }

    public bool IsReadable { get; private set; } = true;

    // Built when needed, because storing a path for every folder would use much more memory.
    public string Path
    {
        get
        {
            var names = new Stack<string>();
            for (var node = this; node is not null; node = node.Parent)
            {
                names.Push(node.Name);
            }

            var root = names.Pop();
            return names.Count == 0 ? root : $@"{root.TrimEnd('\\')}\{string.Join('\\', names)}";
        }
    }

    public void SetContents(IReadOnlyCollection<FolderNode> children, FolderTotals ownFiles, bool isReadable)
    {
        _children = [.. children];
        Totals = ownFiles;
        IsReadable = isReadable;
    }

    /// <summary>Adds each folder to its parent. Call once, on the first folder, after the scan.</summary>
    public void AddUpTotals()
    {
        // A list instead of recursion, because folders can be nested thousands deep.
        var parentsFirst = new List<FolderNode> { this };
        for (var i = 0; i < parentsFirst.Count; i++)
        {
            parentsFirst.AddRange(parentsFirst[i]._children);
        }

        for (var i = parentsFirst.Count - 1; i >= 0; i--)
        {
            var node = parentsFirst[i];
            foreach (var child in node._children)
            {
                node.Totals += child.Totals;
            }

            Array.Sort(node._children, (a, b) => b.Totals.AllocatedSize.CompareTo(a.Totals.AllocatedSize));
        }
    }
}
