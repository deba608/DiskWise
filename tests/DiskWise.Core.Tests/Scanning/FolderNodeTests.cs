using DiskWise.Core.Scanning;

namespace DiskWise.Core.Tests.Scanning;

public class FolderNodeTests
{
    [Fact]
    public void Totals_include_every_level_and_biggest_children_come_first()
    {
        var root = new FolderNode(@"C:\", null);
        var small = new FolderNode("small", root);
        var big = new FolderNode("big", root);
        var deep = new FolderNode("deep", big);
        root.SetContents([small, big], new(1, 1, 1), true);
        small.SetContents([], new(10, 5, 1), true);
        big.SetContents([deep], new(0, 0, 0), true);
        deep.SetContents([], new(100, 90, 2), true);

        root.AddUpTotals();

        Assert.Equal(new FolderTotals(111, 96, 4), root.Totals);
        Assert.Equal(new FolderTotals(100, 90, 2), big.Totals);
        Assert.Equal([big, small], root.Children);
    }

    [Fact]
    public void Path_joins_names_from_the_root()
    {
        var root = new FolderNode(@"C:\", null);

        Assert.Equal(@"C:\Users\a.", new FolderNode("a.", new FolderNode("Users", root)).Path);
        Assert.Equal(@"C:\", root.Path);
        Assert.Equal(@"D:\Data\x", new FolderNode("x", new FolderNode(@"D:\Data", null)).Path);
    }

    [Fact]
    public void Very_deep_folders_do_not_overflow()
    {
        var root = new FolderNode("r", null);
        var last = root;
        for (var i = 0; i < 100_000; i++)
        {
            var next = new FolderNode("x", last);
            last.SetContents([next], default, true);
            last = next;
        }

        last.SetContents([], new(7, 7, 1), true);
        root.AddUpTotals();

        Assert.Equal(7, root.Totals.AllocatedSize);
    }
}
