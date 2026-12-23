using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DiskWise.App.Controls;

namespace DiskWise.App.Tests;

/// <summary>Tests that open a window run one at a time, because only one window can be active.</summary>
[CollectionDefinition(nameof(Screen), DisableParallelization = true)]
public sealed class ScreenCollection;

/// <summary>Runs a test in a small real window on its own thread.</summary>
internal static class Screen
{
    public static void Settle(Window window) => window.Dispatcher.Invoke(() => { }, DispatcherPriority.SystemIdle);

    public static async Task OnScreen(Action<Window, StackPanel> test)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            Window? window = null;
            try
            {
                var page = new StackPanel();
                var pages = new ContentControl { Content = page, Focusable = false };
                window = new Window
                {
                    Width = 300,
                    Height = 200,
                    ShowInTaskbar = false,
                    Content = new DockPanel { Children = { new Button { Content = "Menu" }, pages } },
                };
                FocusKeeper.Attach(window, pages);
                window.Show();
                window.Activate();
                Settle(window);
                test(window, page);
                done.SetResult();
            }
            catch (Exception error)
            {
                done.SetException(error);
            }
            finally
            {
                window?.Close();
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await done.Task;
    }
}
