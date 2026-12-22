using System.Windows.Controls;
using System.Windows.Input;
using DiskWise.App.ViewModels;

namespace DiskWise.App.Views;

public partial class CleanView : System.Windows.Controls.UserControl
{
    public CleanView() => InitializeComponent();

    private void OnGroupKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Space && Keyboard.Modifiers == ModifierKeys.None
            && e.OriginalSource is ListBoxItem { DataContext: CleanRow { Available: true } row })
        {
            row.Selected = !row.Selected;
            e.Handled = true;
        }
    }
}
