using CommunityToolkit.Mvvm.ComponentModel;
using DiskWise.Core;
using DiskWise.Core.Cleanup;

namespace DiskWise.App.ViewModels;

/// <summary>Says what will happen to the groups below it.</summary>
public sealed class CleanHeading(string text, bool permanent = false) : ListLine
{
    public string Text => text;
    public bool IsPermanent => permanent;
    public override string Spoken => text;
    public override bool IsHeading => true;
}

/// <summary>One group of files that a cleanup rule found.</summary>
public sealed partial class CleanRow(CleanupGroup group, Action changed, Action opened) : ListLine, IGroupLine, ITickLine
{
    private bool _isOpen;

    public CleanupGroup Group => group;
    public string Name => group.Rule.Name;
    public bool Available => group.Count > 0;
    public bool CanTick => Available;
    public bool IsPermanent => group.Rule.Action == "permanent";
    public string Size => SizeText.Format(group.Bytes);
    public string Count => group.Count == 1 ? "1 file" : $"{group.Count:N0} files";
    public bool ReviewFirst => Available && group.Rule.Risk != "low";

    /// <summary>True when the group can be cleaned after its browser is closed.</summary>
    public bool WaitsForApp => !Available && group.Rule.RequiresClosed.Length > 0
        && group.Note?.StartsWith("Close ", StringComparison.Ordinal) == true;

    /// <summary>True when something was left out. A program that is not installed leaves nothing out.</summary>
    public bool HasSkips => group.Note is not null && !WaitsForApp && group.Note != "No matching location found.";

    public bool ShowCaution => HasSkips || WaitsForApp;

    public string Details => Available ? group.Rule.Explanation : group.Note ?? "Nothing to clean.";

    public override string Spoken => !Available ? $"{Name}. {Details}"
        : $"{Name}, {(Selected ? "ticked" : "not ticked")}, {(IsOpen ? "open" : "closed")}, {Count}, {Size}. "
            + (IsPermanent ? "Deleted permanently. " : "Moved to the Recycle Bin. ")
            + (ReviewFirst ? "Review first. " : "") + Details
            + (HasSkips ? " Some locations were skipped." : "");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Spoken))]
    public partial bool Selected { get; set; }

    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (Available && SetProperty(ref _isOpen, value))
            {
                OnPropertyChanged(nameof(Spoken));
                opened();
            }
        }
    }

    public void Toggle()
    {
        if (CanTick)
        {
            Selected = !Selected;
        }
    }

    partial void OnSelectedChanged(bool value) => changed();
}

/// <summary>One exact file inside an opened group.</summary>
public sealed class CleanFile(CleanupItem item) : ListLine
{
    public string Path => item.Path;
    public string Size => item.Size;
    public override string Spoken => item.ToString();
}

/// <summary>What was left out of an opened group.</summary>
public sealed class CleanNote(string text) : ListLine
{
    public string Text => text;
    public override string Spoken => text;
}

/// <summary>The Recycle Bin. Emptying it is a separate action with its own confirmation.</summary>
public sealed class CleanBin(CleanupGroup group, Action empty) : ListLine, IEnterLine
{
    public CleanupGroup Group => group;
    public bool Available => group.Count > 0;

    public string Text => Available
        ? $"{(group.Count == 1 ? "1 item" : $"{group.Count:N0} items")}, {SizeText.Format(group.Bytes)} on all drives"
        : group.Note ?? "The Recycle Bin is empty.";

    public override string Spoken => Available ? $"Recycle Bin, {Text}. Press Enter to empty it." : $"Recycle Bin. {Text}";

    public void Enter() => empty();
}

/// <summary>Stands in for the groups with nothing to clean, until it is opened.</summary>
public sealed class CleanFold(int groups, int skipped, Action opened) : ListLine, IGroupLine
{
    private bool _isOpen;

    public string Text => (groups == 1 ? "1 group has nothing to clean." : $"{groups} groups have nothing to clean.")
        + (skipped == 0 ? "" : groups == 1 ? " It has skipped locations."
            : skipped == 1 ? " 1 of them has skipped locations." : $" {skipped} of them have skipped locations.");

    public override string Spoken => $"{Text} {(IsOpen ? "Open" : "Closed")}";

    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (SetProperty(ref _isOpen, value))
            {
                OnPropertyChanged(nameof(Spoken));
                opened();
            }
        }
    }
}

/// <summary>Files that ended the same way, for example skipped for the same reason.</summary>
public sealed record ResultGroup(string Title, IReadOnlyList<string> Paths);

public sealed class CleanResult(ResultGroup group, Action opened) : ListLine, IGroupLine
{
    private bool _isOpen;

    public ResultGroup Group => group;
    public string Text => group.Title;
    public bool CanOpen => group.Paths.Count > 0;
    public override string Spoken => CanOpen ? $"{Text}, {(IsOpen ? "open" : "closed")}" : Text;

    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (CanOpen && SetProperty(ref _isOpen, value))
            {
                OnPropertyChanged(nameof(Spoken));
                opened();
            }
        }
    }
}

public sealed class CleanPath(string path) : ListLine
{
    public string Path => path;
    public override string Spoken => path;
}
