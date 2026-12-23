using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using DiskWise.App.Controls;
using DiskWise.App.ViewModels;
using static DiskWise.App.Tests.Screen;

namespace DiskWise.App.Tests;

[Collection(nameof(Screen))]
public sealed class HomeControlsTests
{
    [Fact]
    public void Bar_segments_follow_their_shares_and_stay_inside()
    {
        UsagePart[] parts = [new("A", 1, 0.5), new("B", 1, 0.25), new("Other", 0, 0)];
        var segments = UsageBar.Layout(parts, 400);
        Assert.Equal([(0, 198), (200, 98)], segments.Select(s => (s.Left, s.Width)));
        Assert.Equal([1, 0.75], segments.Select(s => s.Opacity));
        Assert.Empty(UsageBar.Layout(parts, 0));
        Assert.Equal(400, Assert.Single(UsageBar.Layout([new("Used", 1, 1.0000001)], 400)).Width);
    }

    [Fact]
    public void Other_is_the_faintest_part_even_with_few_parts() =>
        Assert.Equal([1, 0.35], UsageBar.Layout([new("A", 1, 0.5), new("Other", 1, 0.2)], 400).Select(s => s.Opacity));

    [Fact]
    public Task Bar_is_read_as_one_sentence() => OnScreen((window, page) =>
    {
        var bar = new UsageBar { Height = 16 };
        AutomationProperties.SetName(bar, "110 GB used of 200 GB");
        page.Children.Add(bar);
        Settle(window);
        var peer = UIElementAutomationPeer.CreatePeerForElement(bar);
        Assert.Equal("110 GB used of 200 GB", peer.GetName());
        Assert.True(peer.IsControlElement());
    });

    [Fact]
    public Task Main_button_uses_the_accent_style_only_while_it_is_main() => OnScreen((window, page) =>
    {
        var accent = new Style(typeof(Button));
        page.Resources["AccentButtonStyle"] = accent;
        var button = new Button { Content = "Scan" };
        page.Children.Add(button);
        MainButton.SetIsMain(button, true);
        Settle(window);
        Assert.Same(accent, button.Style);
        MainButton.SetIsMain(button, false);
        Settle(window);
        Assert.NotSame(accent, button.Style);
    });
}
