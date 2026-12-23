using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DiskWise.App.Controls;
using DiskWise.App.ViewModels;

namespace DiskWise.App.Tests;

[Collection(nameof(Screen))]
public sealed class TreemapTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task High_contrast_draws_borders_in_place_of_tints(bool outlined) => Screen.OnScreen((window, page) =>
    {
        var map = new Treemap
        {
            Width = 200,
            Height = 100,
            Data = new([new SpaceRow("Big", @"C:\Big", 100, 1, null)], 0),
            TileBrush = Brushes.Blue,
            TextBrush = Brushes.Red,
            Outlined = outlined,
        };
        map.Measure(new(200, 100));
        map.Arrange(new(0, 0, 200, 100));

        var picture = new RenderTargetBitmap(200, 100, 96, 96, PixelFormats.Pbgra32);
        picture.Render(map);
        var pixels = new byte[200 * 100 * 4];
        picture.CopyPixels(pixels, 200 * 4, 0);

        // The first pixel is far from the label, the second on the left edge.
        Assert.Equal(outlined, Alpha(150, 80) == 0);
        Assert.Equal(outlined, Alpha(0, 60) > 200);

        int Alpha(int x, int y) => pixels[(((y * 200) + x) * 4) + 3];
    });
}
