using System.Windows;
using System.Windows.Controls;

namespace DiskWise.App.Controls;

/// <summary>Gives a button the accent style while it is the main action of the page.</summary>
public static class MainButton
{
    public static readonly DependencyProperty IsMainProperty = DependencyProperty.RegisterAttached(
        "IsMain", typeof(bool), typeof(MainButton), new PropertyMetadata(false, OnChanged));

    public static bool GetIsMain(DependencyObject element) => (bool)element.GetValue(IsMainProperty);

    public static void SetIsMain(DependencyObject element, bool value) => element.SetValue(IsMainProperty, value);

    private static void OnChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
    {
        if (element is not Button button)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            button.SetResourceReference(FrameworkElement.StyleProperty, "AccentButtonStyle");
        }
        else
        {
            button.ClearValue(FrameworkElement.StyleProperty);
        }
    }
}
