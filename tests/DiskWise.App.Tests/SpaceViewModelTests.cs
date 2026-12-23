using System.Globalization;
using DiskWise.App.ViewModels;

namespace DiskWise.App.Tests;

public class SpaceViewModelTests
{
    private readonly SpaceFakes _fakes = new();

    public SpaceViewModelTests() => CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

    private async Task<SpaceViewModel> Scanned(string? pickedFolder = null)
    {
        var space = _fakes.Create(pickedFolder);
        await space.LoadCommand.ExecuteAsync(null);
        await space.ScanCommand.ExecuteAsync(null);
        return space;
    }

    private static async Task Until(Func<bool> condition)
    {
        for (var i = 0; i < 500 && !condition(); i++)
        {
            await Task.Delay(10);
        }

        Assert.True(condition());
    }

    [Fact]
    public async Task Offers_drives_that_have_a_size_and_does_not_scan_by_itself()
    {
        var space = _fakes.Create();
        await space.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["C:", "Data (D:)"], space.Targets.Select(t => t.Label));
        Assert.Equal("C:", space.SelectedTarget?.Label);
        Assert.Empty(_fakes.Scanned);
        Assert.False(space.HasResult);
    }

    [Fact]
    public async Task Lists_folders_and_files_biggest_first_with_their_share()
    {
        var space = await Scanned();

        Assert.Equal([@"C:\"], _fakes.Scanned);
        Assert.Equal(["Big", "root.bin", "Small"], space.Rows.Select(r => r.Name));
        Assert.Equal(["60.0 GB", "30.0 GB", "10.0 GB"], space.Rows.Select(r => r.SizeLabel));
        Assert.Equal(["60%", "30%", "10%"], space.Rows.Select(r => r.ShareLabel));
    }

    [Fact]
    public async Task Says_what_is_not_accounted_for()
    {
        _fakes.UnreadableFolders = 466;

        var space = await Scanned();

        Assert.StartsWith("Scanned 100.0 GB at ", space.ScannedText);
        Assert.Equal("10.0 GB not accounted for · 466 folders could not be read", space.Gaps);
        Assert.Contains("protected folders", space.GapsReason);
    }

    [Fact]
    public async Task Opening_and_going_up_moves_through_the_folders()
    {
        var space = await Scanned();
        Assert.False(space.UpCommand.CanExecute(null));

        await space.OpenCommand.ExecuteAsync(space.Rows[0]);
        Assert.Equal(["C:", "Big"], space.Breadcrumbs.Select(b => b.Label));
        Assert.Equal("Inner", Assert.Single(space.Rows).Name);

        await space.UpCommand.ExecuteAsync(null);
        Assert.Equal(3, space.Rows.Count);
        Assert.Equal("Big", space.SelectedRow?.Name);
    }

    [Fact]
    public async Task Breadcrumb_opens_that_folder()
    {
        var space = await Scanned();
        await space.OpenCommand.ExecuteAsync(space.Rows[0]);
        await space.OpenCommand.ExecuteAsync(space.Rows[0]);
        Assert.Equal(3, space.Breadcrumbs.Count);

        await space.GoToCommand.ExecuteAsync(space.Breadcrumbs[0]);

        Assert.Single(space.Breadcrumbs);
    }

    [Fact]
    public async Task Opening_a_file_does_nothing()
    {
        var space = await Scanned();

        await space.OpenCommand.ExecuteAsync(space.Rows[1]);

        Assert.Single(space.Breadcrumbs);
    }

    [Fact]
    public async Task Sorting_by_name_changes_the_list_but_not_the_treemap()
    {
        var space = await Scanned();

        await space.SortCommand.ExecuteAsync("Name");

        Assert.Equal(["Big", "root.bin", "Small"], space.Rows.Select(r => r.Name));
        await space.SortCommand.ExecuteAsync("Name");
        Assert.Equal(["Small", "root.bin", "Big"], space.Rows.Select(r => r.Name));
        Assert.Equal(["Big", "root.bin", "Small"], space.Treemap.Rows.Select(r => r.Name));
    }

    [Fact]
    public async Task Treemap_uses_the_same_rows_as_the_list()
    {
        var space = await Scanned();

        Assert.All(space.Treemap.Rows, r => Assert.Contains(r, space.Rows));
        Assert.Equal(0, space.Treemap.RestSize);
    }

    [Fact]
    public async Task Files_that_cannot_be_listed_are_mentioned()
    {
        _fakes.FilesReadable = false;

        var space = await Scanned();

        Assert.Equal(["Big", "Small"], space.Rows.Select(r => r.Name));
        Assert.Equal("The files in this folder could not be read.", space.Notice);
    }

    [Fact]
    public async Task Shows_biggest_files_and_types()
    {
        var space = await Scanned();

        var file = Assert.Single(space.BiggestFiles);
        Assert.Equal(("movie.mkv", @"C:\Big\Inner", "50.0 GB"), (file.Name, file.Folder, file.SizeLabel));
        Assert.Equal([".mkv", "No extension"], space.FileTypes.Select(t => t.Name));
        Assert.Equal("50%", space.FileTypes[0].ShareLabel);
    }

    [Fact]
    public async Task Apps_with_a_size_come_first_and_others_say_not_available()
    {
        _fakes.Apps = [new("Alpha", null, null), new("Beta", "Maker", 5 * SpaceFakes.GB), new("Gamma", null, 6 * SpaceFakes.GB)];
        var space = _fakes.Create();

        await space.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["Gamma", "Beta", "Alpha"], space.Apps.Select(a => a.Name));
        Assert.Equal("Not available", space.Apps[2].SizeLabel);
    }

    [Fact]
    public async Task Cancel_keeps_the_previous_result()
    {
        var space = await Scanned();
        var started = new TaskCompletionSource();
        _fakes.DuringScan = async token =>
        {
            started.SetResult();
            await Task.Delay(Timeout.Infinite, token);
        };

        var scan = space.ScanCommand.ExecuteAsync(null);
        await started.Task;
        Assert.True(space.IsScanning);
        Assert.False(space.CanChooseTarget);
        space.CancelCommand.Execute(null);
        await scan;

        Assert.False(space.IsScanning);
        Assert.Equal("Scan cancelled.", space.Notice);
        Assert.Equal(3, space.Rows.Count);
    }

    [Fact]
    public async Task Unexpected_problem_shows_a_plain_message()
    {
        _fakes.DuringScan = _ => throw new InvalidOperationException("raw detail");

        var space = await Scanned();

        Assert.Equal("The scan stopped because of a problem. Try again.", space.Notice);
        Assert.False(space.IsScanning);
    }

    [Fact]
    public async Task Bar_describes_the_selected_folder()
    {
        var space = await Scanned();
        Assert.Equal("Big, 60.0 GB, 60% of this folder", space.SelectionText);
        Assert.True(space.CanOpenFolder);
        space.SelectedRow = null;
        Assert.Equal("Nothing selected.", space.SelectionText);
        Assert.False(space.CanOpenFolder);
    }

    [Fact]
    public async Task A_file_cannot_be_opened_as_a_folder()
    {
        var space = await Scanned();
        Assert.Equal("Only files can be moved, one at a time.", space.RecycleHelp);
        var changed = new List<string?>();
        space.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        space.SelectedRow = space.Rows.Single(r => r.Name == "root.bin");
        Assert.False(space.CanOpenFolder);
        Assert.Null(space.RecycleHelp);
        Assert.Equal("root.bin, 30.0 GB, 30% of this folder", space.SelectionText);
        Assert.Superset(new HashSet<string?> { "SelectionText", "CanOpenFolder", "RecycleHelp" }, changed.ToHashSet());
    }

    [Fact]
    public async Task Bars_of_the_other_views_describe_their_own_lists()
    {
        _fakes.Apps = [new("Alpha", null, null), new("Beta", "Maker", 5 * SpaceFakes.GB)];
        var space = await Scanned();
        Assert.Equal("Nothing selected.", space.FileSelectionText);
        space.SelectedFile = space.BiggestFiles[0];
        Assert.Equal(@"movie.mkv, 50.0 GB, in C:\Big\Inner", space.FileSelectionText);
        Assert.Equal("100.0 GB in 8 files", space.TypesTotal);
        Assert.Equal("2 apps", space.AppsTotal);
    }

    [Theory]
    [InlineData(@"C:\pagefile.sys", true)]
    [InlineData(@"D:\HIBERFIL.SYS", true)]
    [InlineData(@"C:\swapfile.sys", true)]
    [InlineData(@"C:\Big\pagefile.sys", false)]
    [InlineData(@"C:\movie.mkv", false)]
    public void Windows_files_carry_a_hint(string path, bool hint)
    {
        var row = new SpaceRow(System.IO.Path.GetFileName(path), path, SpaceFakes.GB, 0.5, null);
        Assert.Equal(hint ? "Windows manages this file. Leave it alone." : null, row.Hint);
        Assert.Equal(hint, row.ToString().EndsWith("Leave it alone.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Gaps_are_always_visible()
    {
        _fakes.UnreadableFolders = 14;
        var space = await Scanned();
        Assert.True(space.HasGaps);
        Assert.Equal("10.0 GB not accounted for · 14 folders could not be read", space.Gaps);
        Assert.Contains("missing from the totals", space.GapsReason);

        _fakes.UnreadableFolders = 1;
        _fakes.OnlineOnlyFiles = 3;
        _fakes.IsApproximate = true;
        await space.ScanCommand.ExecuteAsync(null);
        Assert.Equal("10.0 GB not accounted for · 1 folder could not be read · 3 online-only items left unopened · Sizes are approximate",
            space.Gaps);
        Assert.Contains("this drive does not report exact ones", space.GapsReason);
        Assert.Contains("nothing was downloaded", space.GapsReason);
    }

    [Theory]
    [InlineData(null, "1.0 GB read of 110.0 GB used")]
    [InlineData(@"E:\Photos", "1.0 GB read")]
    public async Task Progress_compares_with_used_space(string? folder, string expected)
    {
        var space = _fakes.Create(folder);
        await space.LoadCommand.ExecuteAsync(null);
        if (folder is not null)
        {
            space.ChooseFolderCommand.Execute(null);
        }

        var go = new TaskCompletionSource();
        _fakes.DuringScan = _ => go.Task;
        var scan = space.ScanCommand.ExecuteAsync(null);
        // The folder is written last, so the other two are complete by then.
        await Until(() => space.ProgressFolder.Length > 0);
        Assert.Equal(expected, space.ProgressText);
        Assert.Equal("1 file", space.ProgressFiles);
        Assert.False(space.ShowViews);
        Assert.False(space.ShowIntro);
        go.SetResult();
        await scan;
        Assert.True(space.ShowViews);
    }

    [Fact]
    public async Task Page_names_the_chosen_drive_or_folder()
    {
        var space = _fakes.Create(@"E:\Photos");
        Assert.Equal("Space used", space.Title);
        await space.LoadCommand.ExecuteAsync(null);
        Assert.Equal(("Space used on C:", "See what is using C:", "Scan C:"), (space.Title, space.IntroTitle, space.ScanText));
        Assert.True(space.ShowIntro);

        space.ChooseFolderCommand.Execute(null);
        Assert.Equal(("Space used in Photos", "See what is using Photos", "Scan this folder"), (space.Title, space.IntroTitle, space.ScanText));

        space.ChooseTargetCommand.Execute(space.Targets[1]);
        Assert.Equal("Space used on D:", space.Title);
        Assert.Empty(_fakes.Scanned);
    }

    [Fact]
    public async Task Each_drive_keeps_its_own_result()
    {
        var space = await Scanned();

        space.SelectedTarget = space.Targets[1];
        Assert.False(space.HasResult);
        Assert.Empty(space.Rows);

        space.SelectedTarget = space.Targets[0];
        await Until(() => space.Rows.Count == 3);
        Assert.True(space.HasResult);
    }

    [Fact]
    public async Task A_chosen_folder_can_be_scanned_and_has_no_drive_comparison()
    {
        var space = _fakes.Create(@"E:\Photos");
        await space.LoadCommand.ExecuteAsync(null);

        space.ChooseFolderCommand.Execute(null);
        await space.ScanCommand.ExecuteAsync(null);

        Assert.Equal(@"E:\Photos", space.SelectedTarget?.Label);
        Assert.Equal([@"E:\Photos"], _fakes.Scanned);
        Assert.Equal("", space.Gaps);
        Assert.False(space.HasGaps);
    }

    [Fact]
    public async Task Reloading_drives_keeps_the_chosen_one()
    {
        var space = await Scanned();
        space.SelectDrive("D:");

        await space.LoadCommand.ExecuteAsync(null);

        Assert.Equal("Data (D:)", space.SelectedTarget?.Label);
    }

    [Fact]
    public async Task Show_in_file_explorer_says_when_the_item_is_gone()
    {
        var space = await Scanned();

        space.ShowCommand.Execute(space.Rows[1].Path);
        Assert.Equal([@"C:\root.bin"], _fakes.Shown);
        Assert.Null(space.Notice);

        _fakes.PathsExist = false;
        space.ShowCommand.Execute(space.Rows[1].Path);
        Assert.Equal("That item is no longer there. Scan again to update the list.", space.Notice);
        Assert.False(space.ShowCommand.CanExecute(null));
    }
}
