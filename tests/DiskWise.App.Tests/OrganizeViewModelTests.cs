using DiskWise.App.ViewModels;
using DiskWise.Core.Operations;

namespace DiskWise.App.Tests;

public sealed class OrganizeViewModelTests : IOrganizePlanner
{
    public string Downloads => @"C:\Downloads";
    public string Desktop => @"C:\Desktop";

    public Task<OrganizationPlan> PreviewAsync(string folder, CancellationToken token) =>
        Task.FromResult(new OrganizationPlan([
            new("report.pdf", new(new(folder + @"\report.pdf", SpaceFakes.Identity),
                folder + @"\Documents\report (2).pdf"), "Name exists"),
            new("holiday.jpg", new(new(folder + @"\holiday.jpg", SpaceFakes.Identity),
                folder + @"\Images\holiday.jpg"), ""),
            new("setup.part", null, "Unfinished download"),
        ]));

    [Fact]
    public async Task Allows_unticking_and_invalidates_preview_on_folder_change()
    {
        var page = new OrganizeViewModel(this, () => null);
        await page.PreviewCommand.ExecuteAsync(null);
        Assert.Equal(2, page.SelectedCount);
        Assert.Equal(@"Documents\report (2).pdf", page.Rows[0].Destination);
        Assert.False(page.Rows[2].Available);
        page.Rows[0].Selected = false;
        Assert.Equal(1, page.SelectedCount);
        page.ChooseCommand.Execute("Desktop");
        Assert.Empty(page.Rows);
        Assert.Equal(Desktop, page.Folder);
    }
}
