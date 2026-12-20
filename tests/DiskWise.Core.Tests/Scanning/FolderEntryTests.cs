using DiskWise.Core.Scanning;

namespace DiskWise.Core.Tests.Scanning;

public class FolderEntryTests
{
    private static FolderEntry Entry(FileAttributes attributes, uint tag = 0) =>
        new("name", 0, 0, attributes, tag, null);

    [Theory]
    [InlineData(0xA0000003, true)] // Junction or mount point
    [InlineData(0xA000000C, true)] // Symbolic link
    [InlineData(0x9000001A, false)] // OneDrive
    [InlineData(0x80000017, false)] // File compressed by Windows
    public void Only_tags_that_lead_elsewhere_are_links(uint tag, bool expected) =>
        Assert.Equal(expected, Entry(FileAttributes.Directory | FileAttributes.ReparsePoint, tag).IsLink);

    [Fact]
    public void A_tag_without_the_reparse_attribute_is_ignored() =>
        Assert.False(Entry(FileAttributes.Directory, 0xA0000003).IsLink);

    [Theory]
    [InlineData(0x1000, true)] // Offline
    [InlineData(0x40000, true)] // Recall on open
    [InlineData(0x400000, true)] // Recall on data access
    [InlineData(0x20, false)] // Archive, a normal file
    public void Online_only_is_read_from_attributes(int attributes, bool expected) =>
        Assert.Equal(expected, Entry((FileAttributes)attributes).IsOnlineOnly);
}
