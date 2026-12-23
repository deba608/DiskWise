using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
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

    [Fact]
    public Task Focus_returns_to_the_button_after_its_question_is_closed() => OnScreen((window, page) =>
    {
        var (start, _) = AddButtons(page);
        start.Click += (_, _) =>
        {
            start.IsEnabled = false;
            var cancel = new Button { Content = "Cancel" };
            var question = new Window { Owner = window, Width = 200, Height = 100, ShowInTaskbar = false, Content = cancel };
            question.Loaded += (_, _) =>
            {
                cancel.Focus();
                question.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, question.Close);
            };
            question.ShowDialog();
            start.IsEnabled = true;
        };
        Focus(start);

        start.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Settle(window);
        Assert.Same(start, Keyboard.FocusedElement);
    });

    [Fact]
    public Task Tab_goes_from_the_header_to_the_content_and_then_the_bar() => OnScreen((window, page) =>
    {
        var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.InitializeComponent();
        Button[] order = [new() { Content = "Header" }, new() { Content = "First" }, new() { Content = "Second" }, new() { Content = "Bar" }];
        page.Children.Add(new PageFrame
        {
            Actions = order[0],
            Content = new StackPanel { Children = { order[1], order[2] } },
            Bar = order[3],
        });
        Settle(window);
        Focus(order[0]);

        foreach (var next in order.Skip(1))
        {
            ((UIElement)Keyboard.FocusedElement).MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
            Assert.Same(next, Keyboard.FocusedElement);
        }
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
