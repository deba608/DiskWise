using DiskWise.Windows.Scanning;

namespace DiskWise.Windows.Tests.Scanning;

public sealed class FolderFilesTests : IDisposable
{
    private readonly TestFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public async Task Lists_files_but_not_folders()
    {
        _folder.File("a.bin");
        _folder.File(@"sub\b.bin");

        var files = await new FolderFileReader().ListAsync(_folder.Path, CancellationToken.None);

        Assert.True(files.IsComplete);
        Assert.Equal("a.bin", Assert.Single(files.Files).Name);
    }

    [Fact]
    public async Task Missing_folder_is_not_complete() =>
        Assert.False((await new FolderFileReader().ListAsync($@"{_folder.Path}\gone", CancellationToken.None)).IsComplete);
}
