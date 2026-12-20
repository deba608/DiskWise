using DiskWise.Core.Scanning;

namespace DiskWise.Core.Tests.Scanning;

public class FileStatisticsTests
{
    private static readonly FolderNode Folder = new(@"C:\f", null);

    private static FolderEntry File(string name, long size) => new(name, size, size, FileAttributes.Normal, 0, null);

    [Fact]
    public void Keeps_only_the_biggest_files_in_order()
    {
        var statistics = new FileStatistics(biggestCount: 2);
        foreach (var size in new long[] { 5, 30, 10, 20 })
        {
            statistics.Add(Folder, File($"{size}.bin", size));
        }

        Assert.Equal([@"C:\f\30.bin", @"C:\f\20.bin"], statistics.BiggestFiles().Select(f => f.Path));
    }

    [Fact]
    public void Groups_types_without_regard_to_case()
    {
        var statistics = new FileStatistics(10);
        statistics.Add(Folder, File("a.JPG", 10));
        statistics.Add(Folder, File("b.jpg", 5));
        statistics.Add(Folder, File("README", 1));

        Assert.Equal(
            [new FileTypeTotal(".jpg", 15, 2), new FileTypeTotal("", 1, 1)],
            statistics.FileTypes());
    }

    [Fact]
    public void Results_from_two_workers_are_combined()
    {
        var first = new FileStatistics(2);
        var second = new FileStatistics(2);
        first.Add(Folder, File("a.txt", 1));
        first.Add(Folder, File("b.txt", 9));
        second.Add(Folder, File("c.TXT", 5));

        first.Combine(second);

        Assert.Equal([9, 5], first.BiggestFiles().Select(f => f.AllocatedSize));
        Assert.Equal(new FileTypeTotal(".txt", 15, 3), Assert.Single(first.FileTypes()));
    }
}
