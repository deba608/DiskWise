using System.IO;
using System.Windows;
using DiskWise.App.Controls;
using DiskWise.App.ViewModels;
using DiskWise.App.Views;
using DiskWise.Windows.Apps;
using DiskWise.Windows.Disks;
using DiskWise.Windows.Operations;
using DiskWise.Windows.Scanning;
using DiskWise.Windows.Shell;
using Microsoft.Win32;

namespace DiskWise.App;

public partial class MainWindow : Window
{
    private readonly ShellViewModel _shell;

    public MainWindow()
        : this(CreateShell())
    {
    }

    public MainWindow(ShellViewModel shell)
    {
        _shell = shell;
        InitializeComponent();
        DataContext = _shell;
        FocusKeeper.Attach(this, Pages);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _shell.LoadCommand.Execute(null);

        // Completes the journal if the app stopped during a move last time. It moves nothing.
        _ = new FileMover().RecoverAsync(CancellationToken.None);
    }

    private static ShellViewModel CreateShell()
    {
        var disks = new WindowsDiskInfoProvider();
        var mover = new FileMover();
        var history = new RunHistory();
        var clean = new CleanViewModel(new CleanupAnalyzer(), new FileRemover(), new Exclusions(),
            () => ChooseFolder("Choose a folder to exclude"), Confirm, history);
        return new ShellViewModel(
            new OverviewViewModel(disks),
            new SpaceViewModel(
                disks,
                new FolderScanner(),
                new FolderFileReader(),
                new InstalledAppProvider(),
                new ShellActions(),
                new FileChecker(),
                new FileRemover(),
                PickFolder,
                Confirm),
            Path.GetPathRoot(Environment.SystemDirectory)!.TrimEnd('\\'),
            clean,
            new OrganizeViewModel(new OrganizePlanner(), () => ChooseFolder("Choose a folder to organize"),
                mover, Confirm),
            new HistoryViewModel(history, mover),
            new SettingsViewModel(clean, new AppSettings(), ((App)Application.Current).ApplyTheme));
    }

    private static string? PickFolder() => ChooseFolder("Choose a folder to scan");

    private static string? ChooseFolder(string title)
    {
        var dialog = new OpenFolderDialog { Title = title };
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    private static bool Confirm(Confirmation confirmation) =>
        new ConfirmWindow(confirmation) { Owner = Application.Current.MainWindow }.ShowDialog() == true;

    private void OnSizeChanged(object sender, SizeChangedEventArgs e) =>
        _shell.SetWindowWidth(e.NewSize.Width);
}
