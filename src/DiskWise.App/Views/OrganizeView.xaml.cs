using System.Windows;
using System.Windows.Controls;

namespace DiskWise.App.Views;

public partial class OrganizeView : System.Windows.Controls.UserControl
{
    public OrganizeView() => InitializeComponent();

    private void OnChangeFolder(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        button.ContextMenu.PlacementTarget = button;
        button.ContextMenu.DataContext = DataContext;
        button.ContextMenu.IsOpen = true;
    }
}
