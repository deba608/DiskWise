using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DiskWise.App.Controls;
using static DiskWise.App.Tests.Screen;

namespace DiskWise.App.Tests;

[Collection(nameof(Screen))]
public sealed class FocusKeeperTests
{
    [Fact]
    public Task Focus_moves_to_cancel_while_busy_and_returns_when_done() => OnScreen((window, page) =>
    {
        var (start, cancel) = AddButtons(page);
        Focus(start);

        start.IsEnabled = false;
        cancel.Visibility = Visibility.Visible;
        Settle(window);
        Assert.Same(cancel, Keyboard.FocusedElement);

        cancel.Visibility = Visibility.Collapsed;
        start.IsEnabled = true;
        Settle(window);
        Assert.Same(start, Keyboard.FocusedElement);
    });

    [Fact]
    public Task Focus_stays_where_the_user_moved_it() => OnScreen((window, page) =>
    {
        var (start, cancel) = AddButtons(page);
        var other = new Button { Content = "Other" };
        page.Children.Add(other);
        Settle(window);
        Focus(start);

        start.IsEnabled = false;
        cancel.Visibility = Visibility.Visible;
        Settle(window);
        Focus(other);
        cancel.Visibility = Visibility.Collapsed;
        start.IsEnabled = true;
        Settle(window);
        Assert.Same(other, Keyboard.FocusedElement);
    });

    [Fact]
    public Task Focus_enters_the_new_page_when_the_old_one_is_removed() => OnScreen((window, page) =>
    {
        var (start, _) = AddButtons(page);
        Focus(start);

        var first = new Button { Content = "First" };
        ((ContentControl)page.Parent).Content = new StackPanel { Children = { first, new Button { Content = "Second" } } };
        Settle(window);
        Assert.Same(first, Keyboard.FocusedElement);
    });

    private static (Button Start, Button Cancel) AddButtons(StackPanel page)
    {
        var start = new Button { Content = "Start" };
        var cancel = new Button { Content = "Cancel", Visibility = Visibility.Collapsed };
        FocusKeeper.SetWhileBusy(cancel, true);
        page.Children.Add(start);
        page.Children.Add(cancel);
        Settle(Window.GetWindow(page));
        return (start, cancel);
    }

    private static void Focus(Button button)
    {
        button.Focus();
        Assert.Same(button, Keyboard.FocusedElement);
    }
}
