using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using DiskWise.App.ViewModels;

namespace DiskWise.App.Views;

public partial class SpaceView : UserControl
{
    private SpaceViewModel? _space;
    private bool _returnFocusToList;

    public SpaceView()
    {
        InitializeComponent();
        Loaded += (_, _) => Watch(DataContext as SpaceViewModel);
        Unloaded += (_, _) => Watch(null);
    }

    private void Watch(SpaceViewModel? space)
    {
        if (_space is not null)
        {
            _space.PropertyChanged -= OnSpaceChanged;
        }

        _space = space;
        if (_space is not null)
        {
            _space.PropertyChanged += OnSpaceChanged;
        }
    }

    private void OnChange(object sender, RoutedEventArgs e)
    {
        if (_space is null)
        {
            return;
        }

        var button = (Button)sender;
        var menu = button.ContextMenu;
        menu.Items.Clear();
        foreach (var target in _space.Targets)
        {
            // A text block, because a menu takes an underscore for a shortcut key and hides it.
            var item = new MenuItem
            {
                Header = new TextBlock { Text = target.Label },
                Command = _space.ChooseTargetCommand,
                CommandParameter = target,
                IsChecked = target == _space.SelectedTarget,
            };
            AutomationProperties.SetName(item, target.Label);
            menu.Items.Add(item);
        }

        menu.Items.Add(new Separator());
        menu.Items.Add(new MenuItem { Header = "Choose folder…", Command = _space.ChooseFolderCommand });
        menu.PlacementTarget = button;
        menu.IsOpen = true;
    }

    private void OnFolderKeyDown(object sender, KeyEventArgs e)
    {
        if (_space is null)
        {
            return;
        }

        var (command, parameter) = e.Key switch
        {
            Key.Enter => ((ICommand?)_space.OpenCommand, (object?)_space.SelectedRow),
            Key.Back => (_space.UpCommand, null),
            _ => (null, null),
        };

        if (command?.CanExecute(parameter) == true)
        {
            _returnFocusToList = true;
            command.Execute(parameter);
            e.Handled = true;
        }
    }

    private void OnFolderDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if ((e.OriginalSource as FrameworkElement)?.DataContext is SpaceRow row)
        {
            _space?.OpenCommand.Execute(row);
        }
    }

    // New rows replace the focused one, so keyboard users would otherwise lose their place.
    private void OnSpaceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SpaceViewModel.SelectedRow) || _space?.SelectedRow is not { } row)
        {
            return;
        }

        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            FolderList.ScrollIntoView(row);
            if (_returnFocusToList)
            {
                _returnFocusToList = false;
                (FolderList.ItemContainerGenerator.ContainerFromItem(row) as ListBoxItem)?.Focus();
            }
        });
    }
}
