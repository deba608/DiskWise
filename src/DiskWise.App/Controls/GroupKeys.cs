using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using DiskWise.App.ViewModels;

namespace DiskWise.App.Controls;

/// <summary>
/// Keys for a list with groups: Space ticks, Right opens, Left closes or goes back to the group, Enter switches.
/// Focus stays on the chosen line when opening a group replaces the list.
/// </summary>
public static class GroupKeys
{
    public static readonly DependencyProperty EnabledProperty = DependencyProperty.RegisterAttached(
        "Enabled", typeof(bool), typeof(GroupKeys), new PropertyMetadata(false, OnEnabled));

    public static bool GetEnabled(DependencyObject element) => (bool)element.GetValue(EnabledProperty);

    public static void SetEnabled(DependencyObject element, bool value) => element.SetValue(EnabledProperty, value);

    private static void OnEnabled(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not ListBox list || !(bool)e.NewValue)
        {
            return;
        }

        var hadFocus = false;
        list.PreviewKeyDown += OnKey;
        list.GotKeyboardFocus += (_, _) => hadFocus = true;

        // Focus falls to the window when the focused line is replaced. Any other move means the user left the list.
        list.LostKeyboardFocus += (_, lost) => hadFocus = lost.NewFocus is null or Window || list.IsKeyboardFocusWithin;
        ((INotifyCollectionChanged)list.Items).CollectionChanged += (_, change) =>
        {
            if (hadFocus && change.Action == NotifyCollectionChangedAction.Reset)
            {
                list.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => Restore(list));
            }
        };
    }

    private static void Restore(ListBox list)
    {
        if (Keyboard.FocusedElement is null or Window or ListBoxItem { IsVisible: false } || list.IsKeyboardFocusWithin)
        {
            Focus(list);
        }
    }

    private static void Focus(ListBox list)
    {
        if (list.SelectedItem is not { } item || !list.IsVisible)
        {
            return;
        }

        list.ScrollIntoView(item);
        list.UpdateLayout();
        (list.ItemContainerGenerator.ContainerFromItem(item) as ListBoxItem)?.Focus();
    }

    private static void OnKey(object sender, KeyEventArgs e)
    {
        // Buttons inside a line keep their own keys.
        if (e.OriginalSource is not ListBoxItem { DataContext: { } line } || Keyboard.Modifiers != ModifierKeys.None)
        {
            return;
        }

        var list = (ListBox)sender;
        switch (e.Key)
        {
            case Key.Space when line is ITickLine tick:
                if (tick.CanTick)
                {
                    tick.Toggle();
                }

                break;
            case Key.Enter when line is IEnterLine enter:
                enter.Enter();
                break;
            case Key.Enter when line is IGroupLine group:
                list.SelectedItem = line;
                group.IsOpen = !group.IsOpen;
                break;
            case Key.Right when line is IGroupLine group:
                list.SelectedItem = line;
                group.IsOpen = true;
                break;
            case Key.Left when line is IGroupLine group:
                list.SelectedItem = line;
                group.IsOpen = false;
                break;
            case Key.Left:
                for (var i = list.Items.IndexOf(line); i >= 0; i--)
                {
                    if (list.Items[i] is IGroupLine)
                    {
                        list.SelectedItem = list.Items[i];
                        Focus(list);
                        break;
                    }
                }

                break;
            default:
                return;
        }

        e.Handled = true;
    }
}
