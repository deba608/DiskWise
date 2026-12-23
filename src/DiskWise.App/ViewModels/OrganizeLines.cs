using System.ComponentModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskWise.Core.Operations;

namespace DiskWise.App.ViewModels;

/// <summary>One file or folder from the preview, or what happened to it.</summary>
public sealed partial class MoveChoice : ListLine, ITickLine
{
    public MoveChoice(OrganizeRow row, string? result = null)
    {
        Result = result;
        Row = row;
        Selected = Available;
    }

    public OrganizeRow Row { get; }
    public bool Available => Row.Move is not null;
    public bool CanTick => Available;
    public string? Result { get; }
    public string Destination => Result ?? (Row.Move is { } move
        ? Path.GetRelativePath(Path.GetDirectoryName(move.File.Path)!, move.Destination) : "Left alone");
    public string Note => Row.Problem is { } reason ? SkipReasonText.Format(reason) : Row.Note;

    /// <summary>What the file will be called, when its own name is taken in the new folder.</summary>
    public string? NewName => Row.Move is { } move && Path.GetFileName(move.Destination) is var name && name != Row.Name
        ? "Becomes " + name : null;

    public override string Spoken => $"{Row.Name}, {(Selected ? "ticked" : "not ticked")}"
        + (NewName is null ? "" : ". " + NewName);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Spoken))]
    public partial bool Selected { get; set; }

    public void Toggle()
    {
        if (CanTick)
        {
            Selected = !Selected;
        }
    }
}

/// <summary>The files that would go into one folder.</summary>
public sealed class MoveGroup : FoldingLine, ITickLine
{
    private readonly Action _changed;
    private int _ticked;
    private bool _changingAll;

    public MoveGroup(string folder, IReadOnlyList<MoveChoice> files, Action changed, Action<ListLine> opened)
        : base(opened)
    {
        Folder = folder;
        Files = files;
        _changed = changed;
        _ticked = files.Count(f => f.Selected);
        foreach (var file in files)
        {
            file.PropertyChanged += FileChanged;
        }
    }

    public string Folder { get; }
    public IReadOnlyList<MoveChoice> Files { get; }
    public bool CanTick => true;

    /// <summary>Null when only some files are ticked.</summary>
    public bool? Selected => _ticked == 0 ? false : _ticked == Files.Count ? true : null;

    public string Count => (Files.Count == 1 ? "1 file" : $"{Files.Count:N0} files")
        + (Selected == true ? "" : $", {_ticked:N0} selected");

    public override string Spoken => $"{Folder}, {Selected switch { true => "ticked", false => "not ticked", _ => "partly ticked" }}, "
        + $"{(IsOpen ? "open" : "closed")}, {Count}";

    /// <summary>Ticks every file, or clears them when all were ticked. The page hears about it once.</summary>
    public void Toggle()
    {
        var tick = Selected != true;
        _changingAll = true;
        foreach (var file in Files)
        {
            file.Selected = tick;
        }

        _changingAll = false;
        _ticked = tick ? Files.Count : 0;
        Refresh();
    }

    private void FileChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MoveChoice.Selected) && !_changingAll)
        {
            _ticked += ((MoveChoice)sender!).Selected ? 1 : -1;
            Refresh();
        }
    }

    private void Refresh()
    {
        OnPropertyChanged(nameof(Selected));
        OnPropertyChanged(nameof(Count));
        OnPropertyChanged(nameof(Spoken));
        _changed();
    }
}

/// <summary>Stands in for everything that stays in the folder, until it is opened.</summary>
public sealed class StayFold(IReadOnlyList<MoveChoice> items, Action<ListLine> opened) : FoldingLine(opened)
{
    public IReadOnlyList<MoveChoice> Items => items;

    public string Text { get; } = Describe(items);

    public override string Spoken => $"{Text} {(IsOpen ? "Open" : "Closed")}";

    private static string Describe(IReadOnlyList<MoveChoice> items)
    {
        // The planner marks subfolders with this note.
        var folders = items.Count(i => i.Row.Note == "Folder");
        var files = items.Count - folders;
        var parts = new List<string>();
        if (files > 0)
        {
            parts.Add(files == 1 ? "1 file" : $"{files:N0} files");
        }

        if (folders > 0)
        {
            parts.Add(folders == 1 ? "1 folder" : $"{folders:N0} folders");
        }

        return string.Join(" and ", parts) + (items.Count == 1 ? " stays where it is." : " stay where they are.");
    }
}

/// <summary>One item that stays, with the reason.</summary>
public sealed class StayLine(MoveChoice item) : ListLine
{
    public string Name => item.Row.Name;
    public string Reason => item.Note;
    public override string Spoken => $"{Name}. {Reason}";
}
