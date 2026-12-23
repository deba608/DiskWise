using System.Windows.Controls;
using DiskWise.App.ViewModels;

namespace DiskWise.App.Controls;

/// <summary>
/// The tick box of a group. A normal box clears a partly ticked group, but here the group decides,
/// so the mouse, the keyboard and screen readers all tick every file first.
/// </summary>
public sealed class TickBox : CheckBox
{
    public TickBox() => SetResourceReference(StyleProperty, typeof(CheckBox));

    protected override void OnToggle() => (DataContext as ITickLine)?.Toggle();
}
