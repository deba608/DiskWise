using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using DiskWise.App.Controls;
using DiskWise.App.ViewModels;
using static DiskWise.App.Tests.Screen;

namespace DiskWise.App.Tests;

[Collection(nameof(Screen))]
public sealed class GroupKeysTests
{
    private sealed class Group(Action rebuild) : ListLine, IGroupLine, ITickLine
    {
        private bool _open;
        public int Ticks { get; private set; }
        public bool CanTick { get; set; } = true;
        public void Toggle() => Ticks++;
        public override string Spoken => _open ? "Group, open" : "Group, closed";
        public bool IsOpen
        {
            get => _open;
            set
            {
                if (SetProperty(ref _open, value))
                {
                    OnPropertyChanged(nameof(Spoken));
                    rebuild();
                }
            }
        }
    }

    private sealed class Leaf : ListLine
    {
        public override string Spoken => "File";
    }

    private sealed class Button1 : ListLine, IEnterLine
    {
        public int Presses { get; private set; }
        public void Enter() => Presses++;
        public override string Spoken => "Bin";
    }

    private static void Press(Window window, Key key)
    {
        var target = (UIElement)Keyboard.FocusedElement;
        target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(target)!, 0, key)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent,
        });
        Settle(window);
    }

    private static object? Focused => (Keyboard.FocusedElement as ListBoxItem)?.DataContext;

    [Fact]
    public Task Keys_open_tick_and_keep_focus_when_the_list_is_rebuilt() => OnScreen((window, page) =>
    {
        var list = new ListBox();
        GroupKeys.SetEnabled(list, true);
        var leaf = new Leaf();
        var bin = new Button1();
        Group group = null!;
        group = new Group(() =>
        {
            var selected = list.SelectedItem;
            list.ItemsSource = group.IsOpen ? new object[] { group, leaf, bin } : [group, bin];
            list.SelectedItem = selected == leaf ? group : selected;
        });
        list.ItemsSource = new object[] { group, bin };
        page.Children.Add(list);
        list.SelectedItem = group;
        Settle(window);
        ((ListBoxItem)list.ItemContainerGenerator.ContainerFromItem(group)).Focus();

        Press(window, Key.Space);
        Assert.Equal(1, group.Ticks);
        group.CanTick = false;
        Press(window, Key.Space);
        Assert.Equal(1, group.Ticks);

        Press(window, Key.Right);
        Assert.True(group.IsOpen);
        Assert.Same(group, Focused);
        Press(window, Key.Enter);
        Assert.False(group.IsOpen);
        Press(window, Key.Enter);
        Assert.True(group.IsOpen);

        ((ListBoxItem)list.ItemContainerGenerator.ContainerFromItem(leaf)).Focus();
        Press(window, Key.Space);
        Assert.Equal(1, group.Ticks);
        Press(window, Key.Left);
        Assert.True(group.IsOpen);
        Assert.Same(group, Focused);
        Press(window, Key.Left);
        Assert.False(group.IsOpen);
        Assert.Same(group, Focused);

        ((ListBoxItem)list.ItemContainerGenerator.ContainerFromItem(bin)).Focus();
        Press(window, Key.Enter);
        Assert.Equal(1, bin.Presses);
    });

    [Fact]
    public Task Rebuilding_does_not_take_focus_from_elsewhere() => OnScreen((window, page) =>
    {
        var list = new ListBox { ItemsSource = new object[] { new Leaf() }, SelectedIndex = 0 };
        GroupKeys.SetEnabled(list, true);
        var other = new Button { Content = "Other" };
        page.Children.Add(list);
        page.Children.Add(other);
        Settle(window);
        other.Focus();
        list.ItemsSource = new object[] { new Leaf() };
        list.SelectedIndex = 0;
        Settle(window);
        Assert.Same(other, Keyboard.FocusedElement);
    });

    [Fact]
    public Task Screen_readers_can_jump_to_list_headings() => OnScreen((window, page) =>
    {
        page.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/DiskWise;component/Styles/Pages.xaml"),
        });
        var list = new ListBox { ItemsSource = new object[] { new CleanHeading("Deleted permanently", true), new Leaf() } };
        list.SetResourceReference(FrameworkElement.StyleProperty, "GroupedRows");
        page.Children.Add(list);
        Settle(window);
        var levels = new ListBoxAutomationPeer(list).GetChildren().Select(c => c.GetHeadingLevel());
        Assert.Equal([AutomationHeadingLevel.Level2, AutomationHeadingLevel.None], levels);
    });

    [Fact]
    public Task Opened_group_is_announced_with_its_new_state() => OnScreen((window, page) =>
    {
        page.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/DiskWise;component/Styles/Pages.xaml"),
        });
        var group = new Group(() => { });
        var list = new ListBox { ItemsSource = new object[] { group } };
        list.SetResourceReference(FrameworkElement.StyleProperty, "GroupedRows");
        page.Children.Add(list);
        Settle(window);
        var item = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
        Assert.Equal("Group, closed", System.Windows.Automation.AutomationProperties.GetName(item));
        group.IsOpen = true;
        Settle(window);
        Assert.Equal("Group, open", System.Windows.Automation.AutomationProperties.GetName(item));
    });
}
