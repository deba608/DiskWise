namespace DiskWise.Windows.Tests;

internal static class Skip
{
    /// <summary>Ends the test as "skipped" with a reason. The test runner recognises the start of this message.</summary>
    public static void Test(string reason) => throw new InvalidOperationException($"$XunitDynamicSkip${reason}");
}
