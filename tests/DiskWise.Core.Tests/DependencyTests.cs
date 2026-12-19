using System.Reflection;

namespace DiskWise.Core.Tests;

public class DependencyTests
{
    [Fact]
    public void Core_does_not_depend_on_the_other_projects_or_the_interface()
    {
        var references = Assembly.Load("DiskWise.Core").GetReferencedAssemblies().Select(a => a.Name);

        Assert.DoesNotContain(references, name =>
            name is "DiskWise" or "DiskWise.Windows" or "PresentationFramework" or "PresentationCore");
    }
}
