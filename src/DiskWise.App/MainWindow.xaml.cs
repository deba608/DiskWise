using System.Windows;
using DiskWise.App.ViewModels;

namespace DiskWise.App;

public partial class MainWindow : Window
{
    private readonly ShellViewModel _shell = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _shell;
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e) =>
        _shell.SetWindowWidth(e.NewSize.Width);
}
