using DiskWise.Core.Scanning;
using DiskWise.Windows.Scanning;

namespace DiskWise.Windows.Tests.Scanning;

public sealed class FolderListerTests : IDisposable
{
    private readonly TestFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Returns_name_sizes_and_identity()
    {
        _folder.File("a.bin", 100_000);
        _folder.File(@"sub\inner.bin");

        var listing = FolderLister.List(_folder.Path, CancellationToken.None);

        Assert.Equal((ListingStatus.Complete, false), (listing.Status, listing.IsApproximate));
        Assert.Equal(["a.bin", "sub"], listing.Entries.Select(e => e.Name).Order());
        var file = listing.Entries.Single(e => !e.IsFolder);
        Assert.Equal(100_000, file.LogicalSize);
        Assert.True(file.AllocatedSize >= file.LogicalSize);
        Assert.NotNull(file.Id);
    }

    [Fact]
    public void Folder_larger_than_one_buffer_is_listed_completely()
    {
        for (var i = 0; i < 3000; i++)
        {
            File.WriteAllBytes($@"{_folder.Path}\a file with a fairly long name {i}", []);
        }

        var listing = FolderLister.List(_folder.Path, CancellationToken.None);

        Assert.Equal(3000, listing.Entries.Select(e => e.Name).Distinct().Count());
    }

    [Fact]
    public void Missing_folder_is_reported_not_thrown() =>
        Assert.Equal(ListingStatus.Missing, FolderLister.List($@"{_folder.Path}\gone", CancellationToken.None).Status);

    [Fact]
    public void Simple_listing_gives_the_same_names_and_logical_sizes()
    {
        _folder.File("a.bin", 100_000);
        _folder.File(@"sub\inner.bin");

        var listing = FolderLister.ListSimple(_folder.Path, CancellationToken.None);

        Assert.True(listing.IsApproximate);
        Assert.Equal(
            FolderLister.List(_folder.Path, CancellationToken.None).Entries
                .Select(e => (e.Name, e.IsFolder, e.IsFolder ? 0 : e.LogicalSize)).Order(),
            listing.Entries.Select(e => (e.Name, e.IsFolder, e.LogicalSize)).Order());
    }

    [Fact]
    public void Simple_listing_treats_a_junction_as_a_link()
    {
        Directory.CreateDirectory($@"{_folder.Path}\target");
        TestFolder.Run("cmd", "/c", "mklink", "/J", $@"{_folder.Path}\link", $@"{_folder.Path}\target");

        var listing = FolderLister.ListSimple(_folder.Path, CancellationToken.None);

        Assert.True(listing.Entries.Single(e => e.Name == "link").IsLink);
    }
}
