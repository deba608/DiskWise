using System.Collections;
using System.Windows;
using System.Windows.Controls;

namespace DiskWise.App.Controls;

/// <summary>The layout every page shares: a header, the content, and a bar for the main action.</summary>
public sealed class PageFrame : ContentControl
{
    private const double NarrowBelow = 720;

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(PageFrame), new PropertyMetadata(""));

    public static readonly DependencyProperty NoteProperty = DependencyProperty.Register(
        nameof(Note), typeof(string), typeof(PageFrame));

    public static readonly DependencyProperty ActionsProperty = DependencyProperty.Register(
        nameof(Actions), typeof(object), typeof(PageFrame), new PropertyMetadata(OnPartChanged));

    public static readonly DependencyProperty BarProperty = DependencyProperty.Register(
        nameof(Bar), typeof(object), typeof(PageFrame), new PropertyMetadata(OnPartChanged));

    private static readonly DependencyPropertyKey IsNarrowKey = DependencyProperty.RegisterReadOnly(
        nameof(IsNarrow), typeof(bool), typeof(PageFrame), new PropertyMetadata(false));

    public static readonly DependencyProperty IsNarrowProperty = IsNarrowKey.DependencyProperty;

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>One short line beside the title, such as when the page was last checked.</summary>
    public string? Note
    {
        get => (string?)GetValue(NoteProperty);
        set => SetValue(NoteProperty, value);
    }

    /// <summary>Secondary buttons on the right of the header.</summary>
    public object? Actions
    {
        get => GetValue(ActionsProperty);
        set => SetValue(ActionsProperty, value);
    }

    /// <summary>What is selected and the main action. The bar is hidden when this is null.</summary>
    public object? Bar
    {
        get => GetValue(BarProperty);
        set => SetValue(BarProperty, value);
    }

    /// <summary>True when the note no longer fits beside the title.</summary>
    public bool IsNarrow => (bool)GetValue(IsNarrowProperty);

    protected override IEnumerator LogicalChildren =>
        new[] { Content, Actions, Bar }.Where(part => part is not null).GetEnumerator();

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        SetValue(IsNarrowKey, sizeInfo.NewSize.Width < NarrowBelow);
    }

    // Logical children inherit the page's data and can be found by name, like normal content.
    private static void OnPartChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var frame = (PageFrame)sender;
        if (e.OldValue is not null)
        {
            frame.RemoveLogicalChild(e.OldValue);
        }

        if (e.NewValue is not null)
        {
            frame.AddLogicalChild(e.NewValue);
        }
    }
}
