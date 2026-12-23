using DiskWise.Core.Cleanup;
using DiskWise.Core.Operations;

namespace DiskWise.App.ViewModels;

/// <summary>Collects what happened to each file during one clean, grouped for the results.</summary>
internal sealed class CleanLog
{
    public const string NotConfirmed = "not confirmed: Windows did not confirm the result. Check these files.";

    private readonly HashSet<string> _reached = [];
    private readonly List<string> _deleted = [];
    private readonly List<string> _recycled = [];
    private readonly List<string> _folders = [];
    private readonly Dictionary<string, List<string>> _left = [];
    private readonly List<string> _unconfirmedFolders = [];
    private readonly Dictionary<string, List<string>> _keptFolders = [];

    public int Count => _reached.Count;

    public void Deleted(string path) => Reach(path, _deleted);

    public void Recycled(string path) => Reach(path, _recycled);

    /// <summary>Records a file with a problem. An unconfirmed file may be gone, so it is not called skipped.</summary>
    public void Problem(string path, SkipReason reason) => Reach(path, ListFor(_left,
        reason == SkipReason.Unconfirmed ? NotConfirmed : "skipped: " + SkipReasonText.Format(reason)));

    /// <summary>Records every file without an outcome yet, with what to say about it.</summary>
    public void Leave(IEnumerable<CleanupItem> items, string what)
    {
        foreach (var item in items.Where(i => !_reached.Contains(i.Path)))
        {
            Reach(item.Path, ListFor(_left, what));
        }
    }

    public void Folder(string path, SkipReason? problem) =>
        (problem switch
        {
            null => _folders,
            SkipReason.Unconfirmed => _unconfirmedFolders,
            { } reason => ListFor(_keptFolders, SkipReasonText.Format(reason)),
        }).Add(path);

    public IReadOnlyList<ResultGroup> ToGroups()
    {
        var groups = new List<ResultGroup>();
        Add(_deleted, n => $"Permanently deleted {Quantity(n, "file")}");
        Add(_recycled, n => $"Moved {Quantity(n, "file")} to the Recycle Bin");
        foreach (var (what, paths) in _left)
        {
            Add(paths, n => $"{n:N0} {what}");
        }

        Add(_folders, n => $"Removed {Quantity(n, "empty folder")}");
        Add(_unconfirmedFolders, n => $"{Quantity(n, "folder")} not confirmed: Windows did not confirm the result. Check these folders.");
        foreach (var (reason, paths) in _keptFolders)
        {
            Add(paths, n => $"Kept {Quantity(n, "folder")}: {reason}");
        }

        return groups;

        void Add(List<string> paths, Func<int, string> title)
        {
            if (paths.Count > 0)
            {
                paths.Sort(StringComparer.CurrentCultureIgnoreCase);
                groups.Add(new(title(paths.Count), paths));
            }
        }
    }

    private static string Quantity(int count, string noun) => count == 1 ? $"1 {noun}" : $"{count:N0} {noun}s";

    private void Reach(string path, List<string> list)
    {
        _reached.Add(path);
        list.Add(path);
    }

    private static List<string> ListFor(Dictionary<string, List<string>> lists, string key)
    {
        if (!lists.TryGetValue(key, out var list))
        {
            lists[key] = list = [];
        }

        return list;
    }
}
