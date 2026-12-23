using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using DiskWise.App.ViewModels;
using DiskWise.App.Views;

namespace DiskWise.App.Tests;

public sealed class AccessibilityTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Confirmation_exposes_the_consequences_and_defaults_to_cancel(bool permanent)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var question = new Confirmation("Permanently delete 3 files?", "This cannot be undone.", "Permanently delete", permanent);
                var dialog = new ConfirmWindow(question);
                dialog.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
                Assert.Equal(question.Question, AutomationProperties.GetName(dialog));
                Assert.Equal(question.Details, AutomationProperties.GetHelpText(dialog));
                var button = Assert.IsType<Button>(FocusManager.GetFocusedElement(dialog));
                Assert.True(button.IsDefault);
                Assert.True(button.IsCancel);
                var icon = Assert.IsType<TextBlock>(dialog.FindName("PermanentIcon"));
                Assert.Equal(permanent ? Visibility.Visible : Visibility.Collapsed, icon.Visibility);
                dialog.Close();
                done.SetResult();
            }
            catch (Exception error)
            {
                done.SetException(error);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await done.Task;
    }
}
