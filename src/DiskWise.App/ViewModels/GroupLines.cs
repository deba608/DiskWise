using CommunityToolkit.Mvvm.ComponentModel;

namespace DiskWise.App.ViewModels;

/// <summary>One line of a list that mixes headings, groups and files.</summary>
public abstract class ListLine : ObservableObject
{
    /// <summary>The line as screen readers say it.</summary>
    public abstract string Spoken { get; }

    /// <summary>True for a line that only names what follows, so it cannot be chosen.</summary>
    public virtual bool IsHeading => false;

    public override string ToString() => Spoken;
}

/// <summary>A line that shows or hides the lines that belong to it.</summary>
public interface IGroupLine
{
    bool IsOpen { get; set; }
}

/// <summary>A line with a tick box.</summary>
public interface ITickLine
{
    bool CanTick { get; }

    void Toggle();
}

/// <summary>A line with one button, which Enter presses.</summary>
public interface IEnterLine
{
    void Enter();
}

/// <summary>A line that opens to show more lines below it. Opening tells the page to rebuild its list.</summary>
public abstract class FoldingLine(Action<ListLine> opened) : ListLine, IGroupLine
{
    private bool _isOpen;

    public virtual bool CanOpen => true;

    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (CanOpen && SetProperty(ref _isOpen, value))
            {
                OnPropertyChanged(nameof(Spoken));
                opened(this);
            }
        }
    }
}

/// <summary>Files that ended the same way, for example skipped for the same reason.</summary>
public sealed record ResultGroup(string Title, IReadOnlyList<string> Paths);

/// <summary>One result of a finished run. It opens to show its files.</summary>
public sealed class ResultLine(ResultGroup group, Action<ListLine> opened) : FoldingLine(opened)
{
    public ResultGroup Group => group;
    public string Text => group.Title;
    public override bool CanOpen => group.Paths.Count > 0;
    public override string Spoken => CanOpen ? $"{Text}, {(IsOpen ? "open" : "closed")}" : Text;
}

public sealed class PathLine(string path) : ListLine
{
    public string Path => path;
    public override string Spoken => path;
}
