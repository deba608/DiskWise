using System.Windows.Controls;
using System.Windows.Input;
using DiskWise.App.ViewModels;

namespace DiskWise.App.Views;

public partial class OrganizeView : System.Windows.Controls.UserControl
{
    public OrganizeView() => InitializeComponent();

    private void OnMoveKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Space && Keyboard.Modifiers == ModifierKeys.None
            && e.OriginalSource is ListBoxItem { DataContext: MoveChoice { Available: true } row })
        {
            row.Selected = !row.Selected;
            e.Handled = true;
        }
    }
}
