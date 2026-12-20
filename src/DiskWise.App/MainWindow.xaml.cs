using System.Windows;
using DiskWise.App.ViewModels;
using DiskWise.Windows.Disks;

namespace DiskWise.App;

public partial class MainWindow : Window
{
    private readonly ShellViewModel _shell;

    public MainWindow()
        : this(new ShellViewModel(new OverviewViewModel(new WindowsDiskInfoProvider())))
    {
    }

    public MainWindow(ShellViewModel shell)
    {
        _shell = shell;
        InitializeComponent();
        DataContext = _shell;
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => _shell.RefreshCommand.Execute(null);

    private void OnSizeChanged(object sender, SizeChangedEventArgs e) =>
        _shell.SetWindowWidth(e.NewSize.Width);
}
