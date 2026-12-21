using DiskWise.Windows.Shell;

namespace DiskWise.Windows.Tests.Shell;

public class ShellActionsTests
{
    [Fact]
    public void A_missing_item_is_reported_and_opens_nothing() =>
        Assert.False(new ShellActions().ShowInFileExplorer(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())));
}
