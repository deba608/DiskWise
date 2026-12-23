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
