using System.Reflection;

namespace DiskWise.Windows.Tests;

public class DependencyTests
{
    [Fact]
    public void Windows_does_not_depend_on_the_interface()
    {
        var references = Assembly.Load("DiskWise.Windows").GetReferencedAssemblies().Select(a => a.Name);

        Assert.DoesNotContain(references, name =>
            name is "DiskWise" or "PresentationFramework" or "PresentationCore");
    }
}
