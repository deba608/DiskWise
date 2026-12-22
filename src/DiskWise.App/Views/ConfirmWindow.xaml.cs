using System.Windows;
using DiskWise.App.ViewModels;

namespace DiskWise.App.Views;

/// <summary>Asks before any file is changed. Cancel is the default.</summary>
public partial class ConfirmWindow : Window
{
    public ConfirmWindow(Confirmation confirmation)
    {
        InitializeComponent();
        DataContext = confirmation;
    }

    private void OnConfirm(object sender, RoutedEventArgs e) => DialogResult = true;
}
