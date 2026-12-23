using DiskWise.Core.Cleanup;
using DiskWise.Windows.Operations;
using DiskWise.Windows.Tests.Scanning;

namespace DiskWise.Windows.Tests.Operations;

public sealed class CleanupTests : IDisposable
{
    private readonly TestFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    private Task<IReadOnlyList<CleanupGroup>> Scan(bool busy = false, long count = 0, params string[] excluded) =>
        new CleanupAnalyzer(_folder.Path, Path.Combine(_folder.Path, "Downloads"), _folder.Path,
            _ => busy, () => new(count, count * 20), new(_folder.Path, false))
            .AnalyzeAsync(excluded, new Progress<string>(), default);

    [Theory]
    [InlineData("user-temp", "Temp", "a.tmp", 3)]
    [InlineData("crash-dumps", "CrashDumps", "a.dmp", 7)]
    [InlineData("error-reports", @"Microsoft\Windows\WER\ReportArchive", "a.wer", 7)]
    [InlineData("error-reports", @"Microsoft\Windows\WER\ReportQueue", "a.wer", 7)]
    [InlineData("shader-cache", "D3DSCache", "shader", 7)]
    [InlineData("thumbnails", @"Microsoft\Windows\Explorer", "thumbcache_a.db", 0)]
    [InlineData("chrome-cache", @"Google\Chrome\User Data\Default\Cache", "a", 0)]
    [InlineData("edge-cache", @"Microsoft\Edge\User Data\Profile 2\Code Cache", "a", 0)]
    [InlineData("firefox-cache", @"Mozilla\Firefox\Profiles\default\cache2", "a", 0)]
    [InlineData("partial-downloads", "Downloads", "a.PART", 7)]
    [InlineData("old-installers", "Downloads", "a.MSI", 30)]
    public async Task Checks_only_the_approved_files(string id, string root, string name, int days)
    {
        CleanupGroup Group(IReadOnlyList<CleanupGroup> groups) => groups.Single(g => g.Rule.Id == id);
        Assert.Empty(Group(await Scan()).Items);
        var path = _folder.File(Path.Combine(root, name), 25);
        _folder.File(Path.Combine("outside", name), 25);
        _folder.File(Path.Combine(root, "child", name), 25);
        var browser = id is "chrome-cache" or "edge-cache" or "firefox-cache";
        if (browser)
        {
            Assert.Empty(Group(await Scan()).Items);
            _folder.File(Path.Combine(Path.GetDirectoryName(root)!, id == "firefox-cache" ? "prefs.js" : "Preferences"));
            Assert.Empty(Group(await Scan(true)).Items);
        }

        if (days > 0)
        {
            var old = DateTime.UtcNow.AddDays(-days - 1);
            File.SetLastWriteTimeUtc(path, old);
            Assert.Empty(Group(await Scan()).Items);
            File.SetCreationTimeUtc(path, old);
        }

        var full = Path.Combine(_folder.Path, root);
        TestFolder.Run("cmd", "/c", "mklink", "/J", Path.Combine(full, "link"), Path.Combine(_folder.Path, "outside"));
        var items = Group(await Scan(false, 0, Path.Combine(full, "child"))).Items;
        Assert.Equal(path[4..], Assert.Single(items).Path);
        Assert.Empty(Group(await Scan(false, 0, full)).Items);
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("replaced")]
    [InlineData("occupied")]
    public async Task Removes_only_original_subfolders_left_empty(string state)
    {
        var path = _folder.File(@"Temp\sub\a.tmp", 20);
        var old = DateTime.UtcNow.AddDays(-7);
        File.SetCreationTimeUtc(path, old);
        File.SetLastWriteTimeUtc(path, old);
        var plan = Assert.Single((await Scan()).Single(g => g.Rule.Id == "user-temp").Items);
        var remover = new FileRemover();
        var result = await remover.DeletePermanentlyAsync([plan.File], plan.Folder!, default);
        Assert.True(Assert.Single(result).Succeeded);
        var sub = Path.GetDirectoryName(path)!;
        if (state == "replaced")
        {
            Directory.Move(sub, sub + "-old");
            Directory.CreateDirectory(sub);
        }
        else if (state == "occupied")
        {
            _folder.File(@"Temp\sub\keep.txt");
        }

        await remover.RemoveEmptiedFoldersAsync(plan.Folder!, [plan.Path], default);
        Assert.Equal(state != "empty", Directory.Exists(sub));
        Assert.True(Directory.Exists(Path.GetDirectoryName(sub)));
    }

    [Fact]
    public async Task Redirected_downloads_never_become_permanent_temp_files()
    {
        var path = _folder.File(@"Temp\Downloads\private.txt", 10);
        var old = DateTime.UtcNow.AddDays(-10);
        File.SetCreationTimeUtc(path, old);
        File.SetLastWriteTimeUtc(path, old);
        var analyzer = new CleanupAnalyzer(_folder.Path, Path.Combine(_folder.Path, "Temp", "Downloads"),
            _folder.Path, _ => false, () => null);
        var groups = await analyzer.AnalyzeAsync([], new Progress<string>(), default);
        Assert.Empty(groups.Single(g => g.Rule.Id == "user-temp").Items);
    }

    [Fact]
    public async Task Bin_size_comes_only_from_Windows()
    {
        Assert.Equal(0, (await Scan()).Single(g => g.Rule.Id == "recycle-bin").Count);
        Assert.Equal(40, (await Scan(count: 2)).Single(g => g.Rule.Id == "recycle-bin").Bytes);
    }

    /// <summary>Only asks Windows for the count and size. It never changes the bin.</summary>
    [Fact]
    public void Windows_answers_when_asked_about_the_bin()
    {
        Assert.NotNull(CleanupEnvironment.QueryBin());
    }

    [Fact]
    public void Saves_exclusions_and_refuses_unreadable_settings()
    {
        var path = Path.Combine(_folder.Path, "excluded.json");
        new Exclusions(path).Save([_folder.Path]);
        Assert.Equal(_folder.Path, Assert.Single(new Exclusions(path).Load()));
        File.WriteAllText(path, "[\"..\"]");
        Assert.Throws<InvalidDataException>(() => new Exclusions(path).Load());
    }
}
