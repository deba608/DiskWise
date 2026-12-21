using System.Windows;
using DiskWise.App.Controls;

namespace DiskWise.App.Tests;

public class TreemapLayoutTests
{
    [Fact]
    public void Areas_follow_sizes_and_fill_the_space_without_overlap()
    {
        double[] sizes = [60, 25, 10, 3, 1, 1];

        var tiles = TreemapLayout.Calculate(sizes, new Size(400, 300));

        for (var i = 0; i < sizes.Length; i++)
        {
            Assert.Equal(sizes[i] / 100 * 120_000, tiles[i].Width * tiles[i].Height, 3);
            Assert.True(tiles[i].Right <= 400.001 && tiles[i].Bottom <= 300.001 && tiles[i].X >= 0 && tiles[i].Y >= 0);
            for (var j = 0; j < i; j++)
            {
                var overlap = Rect.Intersect(tiles[i], tiles[j]);
                Assert.True(overlap.IsEmpty || overlap.Width * overlap.Height < 0.01);
            }
        }
    }

    [Fact]
    public void Equal_sizes_become_nearly_square() =>
        Assert.All(
            TreemapLayout.Calculate([1, 1, 1, 1], new Size(200, 200)),
            t => Assert.Equal((100, 100), (t.Width, t.Height)));

    [Fact]
    public void Empty_items_get_no_tile()
    {
        var tiles = TreemapLayout.Calculate([10, 0], new Size(100, 100));

        Assert.Equal(new Rect(0, 0, 100, 100), tiles[0]);
        Assert.True(tiles[1].IsEmpty);
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(100, 0)]
    public void No_room_gives_no_tiles(double width, double height) =>
        Assert.All(TreemapLayout.Calculate([1, 2], new Size(width, height)), t => Assert.True(t.IsEmpty));
}
