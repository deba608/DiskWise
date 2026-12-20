using System.Globalization;

namespace DiskWise.Core.Tests;

public class SizeTextTests
{
    [Theory]
    [InlineData(0L, "0 bytes")]
    [InlineData(1023L, "1,023 bytes")]
    [InlineData(1024L, "1 KB")]
    [InlineData(16777216L, "16 MB")]
    [InlineData(962592768L, "918 MB")]
    [InlineData(1073741823L, "1.0 GB")]
    [InlineData(349858430976L, "325.8 GB")]
    [InlineData(1099511627776L, "1.0 TB")]
    [InlineData(null, "Not available")]
    public void Uses_the_same_units_as_Windows(long? bytes, string expected) =>
        Assert.Equal(expected, SizeText.Format(bytes, CultureInfo.InvariantCulture));
}
