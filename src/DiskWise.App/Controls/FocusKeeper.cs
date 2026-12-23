using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace DiskWise.App.Controls;

/// <summary>Keeps keyboard users in place when the focused control is disabled or its page is replaced.</summary>
public sealed class FocusKeeper
{
    /// <summary>Marks the button that takes focus while a page is busy, normally Cancel.</summary>
    public static readonly DependencyProperty WhileBusyProperty = DependencyProperty.RegisterAttached(
        "WhileBusy", typeof(bool), typeof(FocusKeeper), new PropertyMetadata(false));

    private readonly Window _window;
    private readonly FrameworkElement _pages;
    private UIElement? _returnTo;
    private UIElement? _standIn;
    private UIElement? _lastFocused;

    private FocusKeeper(Window window, FrameworkElement pages)
    {
        _window = window;
        _pages = pages;
        window.GotKeyboardFocus += OnGotFocus;
        window.LostKeyboardFocus += OnLostFocus;
        window.Activated += OnActivated;
    }

    public static void Attach(Window window, FrameworkElement pages) => _ = new FocusKeeper(window, pages);

    public static bool GetWhileBusy(DependencyObject element) => (bool)element.GetValue(WhileBusyProperty);

    public static void SetWhileBusy(DependencyObject element, bool value) => element.SetValue(WhileBusyProperty, value);

    // WPF gives focus to the window itself when the focused control can no longer hold it.
    private void OnGotFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (e.NewFocus != _window)
        {
            if (e.NewFocus != _standIn)
            {
                _returnTo = _standIn = null;
            }

            return;
        }

        if (e.OldFocus is UIElement lost && !CanFocus(lost))
        {
            _returnTo ??= lost;

            // Waits until the page has shown or hidden its controls.
            _window.Dispatcher.BeginInvoke(DispatcherPriority.Input, Recover);
        }
    }

    // WPF gives focus to nothing when a question closes and the button that opened it is still disabled.
    private void OnActivated(object? sender, EventArgs e)
    {
        _window.Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (Keyboard.FocusedElement is null && (_returnTo ??= _lastFocused) is not null)
            {
                Recover();
            }
        });
    }

    private void OnLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (e.OldFocus is UIElement lost && lost != _window)
        {
            _lastFocused = lost;
        }
    }

    private void Recover()
    {
        if (!_window.IsActive || (Keyboard.FocusedElement is { } focused && focused != _window))
        {
            return;
        }

        if (_returnTo is { } origin && CanFocus(origin))
        {
            origin.Focus();
        }
        else if (FindStandIn(_pages) is { } standIn)
        {
            _standIn = standIn;
            standIn.Focus();
        }
        else
        {
            _pages.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }
    }

    private static bool CanFocus(UIElement element) => element.IsVisible && element.IsEnabled;

    private static UIElement? FindStandIn(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            var found = child is UIElement element && GetWhileBusy(element) && CanFocus(element)
                ? element
                : FindStandIn(child);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }
}
