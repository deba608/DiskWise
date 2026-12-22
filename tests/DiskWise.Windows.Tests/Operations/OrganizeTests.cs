using DiskWise.Core.Operations;
using DiskWise.Windows.Operations;
using DiskWise.Windows.Tests.Scanning;

namespace DiskWise.Windows.Tests.Operations;

public sealed class OrganizeTests : IDisposable
{
    private readonly TestFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    private Task<OrganizationPlan> Preview() =>
        new OrganizePlanner(new CleanupFolder(_folder.Path, false)).PreviewAsync(_folder.Path, default);

    [Fact]
    public async Task Plans_only_supported_top_level_files_and_a_second_pass_moves_nothing()
    {
        foreach (var extension in new[] { "JPG", "mp4", "ogg", "PDF", "7z", "msix", "lnk", "url", "part", "crdownload", "bin" })
        {
            _folder.File("item." + extension, 10);
        }

        _folder.File("desktop.ini", 10);
        _folder.File("README", 10);
        File.SetAttributes(_folder.File("hidden.pdf", 10), FileAttributes.Hidden);
        _folder.File(@"Documents\item.PDF", 20);
        _folder.File(@"Documents\item (2).PDF", 20);
        _folder.File("item (3).PDF", 10);
        var preview = await Preview();
        var moves = preview.Rows.Select(r => r.Move).OfType<PlannedMove>().ToArray();
        Assert.Equal(7, moves.Length);
        Assert.Equal(7, moves.Select(m => m.Destination).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(["Archives", "Documents", "Images", "Installers", "Music", "Videos"],
            moves.Select(m => Path.GetFileName(Path.GetDirectoryName(m.Destination))).Distinct().Order());
        Assert.False(Directory.Exists(Path.Combine(_folder.Path, "Images")));
        var mover = new FileMover(Path.Combine(_folder.Path, "journal"), new(_folder.Path, false));
        var run = await mover.MoveAsync(moves, default);
        Assert.All(run.Outcomes, o => Assert.True(o.Succeeded));
        Assert.All((await Preview()).Rows, r => Assert.Null(r.Move));
        Assert.Equal(20, new FileInfo(Path.Combine(_folder.Path, "Documents", "item.PDF")).Length);
    }

    [Fact]
    public async Task Refuses_a_linked_destination()
    {
        _folder.File("a.txt", 1);
        _folder.File(@"real\b.txt", 1);
        TestFolder.Run("cmd", "/c", "mklink", "/J", Path.Combine(_folder.Path, "Documents"), Path.Combine(_folder.Path, "real"));
        Assert.All((await Preview()).Rows, r => Assert.Null(r.Move));
    }
}
