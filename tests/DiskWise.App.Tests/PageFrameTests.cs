using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using DiskWise.App.Controls;
using static DiskWise.App.Tests.Screen;

namespace DiskWise.App.Tests;

[Collection(nameof(Screen))]
public sealed class PageFrameTests
{
    private static ResourceDictionary Styles() => new()
    {
        Source = new Uri("pack://application:,,,/DiskWise;component/Styles/Pages.xaml"),
    };

    private static T Part<T>(PageFrame frame, string name)
        where T : FrameworkElement => Assert.IsAssignableFrom<T>(frame.Template.FindName(name, frame));

    private static PageFrame Show(Window window, StackPanel page, PageFrame frame)
    {
        page.Resources.MergedDictionaries.Add(Styles());
        page.Children.Add(frame);
        Settle(window);
        return frame;
    }

    [Fact]
    public Task Shows_title_as_a_level_one_heading() => OnScreen((window, page) =>
    {
        var frame = Show(window, page, new PageFrame { Title = "Sample" });
        var title = Part<TextBlock>(frame, "PART_Title");
        Assert.Equal("Sample", title.Text);
        Assert.Equal(AutomationHeadingLevel.Level1, AutomationProperties.GetHeadingLevel(title));
    });

    [Theory]
    [InlineData("PART_Title")]
    [InlineData("PART_Note")]
    public Task Header_text_is_read_by_screen_readers(string part) => OnScreen((window, page) =>
    {
        var frame = Show(window, page, new PageFrame { Title = "Sample", Note = "Checked at 10:20" });
        Assert.True(UIElementAutomationPeer.CreatePeerForElement(Part<TextBlock>(frame, part)).IsControlElement());
    });

    [Fact]
    public Task Hides_an_empty_note_and_bar() => OnScreen((window, page) =>
    {
        var frame = Show(window, page, new PageFrame { Title = "Sample" });
        Assert.Equal(Visibility.Collapsed, Part<TextBlock>(frame, "PART_Note").Visibility);
        Assert.Equal(Visibility.Collapsed, Part<Border>(frame, "PART_Bar").Visibility);

        frame.Note = "Checked at 10:20";
        frame.Bar = "Nothing selected";
        Settle(window);
        Assert.Equal(Visibility.Visible, Part<TextBlock>(frame, "PART_Note").Visibility);
        Assert.Equal(Visibility.Visible, Part<Border>(frame, "PART_Bar").Visibility);
    });

    [Fact]
    public Task Note_moves_under_the_title_when_narrow() => OnScreen((window, page) =>
    {
        var actions = new Button { Content = "Check again" };
        var frame = Show(window, page, new PageFrame
        {
            Title = "Sample", Note = "Checked at 10:20", Actions = actions, Width = 1000,
        });
        var title = Part<TextBlock>(frame, "PART_Title");
        var note = Part<TextBlock>(frame, "PART_Note");
        var width = actions.ActualWidth;
        double Below() => note.TranslatePoint(default, frame).Y - title.TranslatePoint(new(0, title.ActualHeight), frame).Y;
        Assert.True(Below() < 0);

        frame.Width = 620;
        Settle(window);
        Assert.True(Below() >= 0);
        Assert.Equal(width, actions.ActualWidth);
    });
}
