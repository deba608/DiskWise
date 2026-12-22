using DiskWise.Core.Disks;

namespace DiskWise.Core.Tests.Disks;

public class DiskHealthTests
{
    [Theory]
    [InlineData(0L, DiskHealth.Healthy)]
    [InlineData(1L, DiskHealth.Warning)]
    [InlineData(2L, DiskHealth.Unhealthy)]
    [InlineData(5L, DiskHealth.Unknown)]
    [InlineData(null, DiskHealth.Unknown)]
    public void Reads_only_the_codes_Windows_documents(long? code, DiskHealth expected) =>
        Assert.Equal(expected, DiskHealthText.From(code));

    [Fact]
    public void Says_who_reported_it_and_only_advises_a_backup_when_there_is_a_problem()
    {
        Assert.Equal("Health: Windows reports no problems.", DiskHealthText.Explain(DiskHealth.Healthy));
        Assert.Equal("Health: not available.", DiskHealthText.Explain(DiskHealth.Unknown));
        Assert.All([DiskHealth.Warning, DiskHealth.Unhealthy],
            health => Assert.Contains("Back up", DiskHealthText.Explain(health)));
    }
}
