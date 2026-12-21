namespace DiskWise.Core.Operations;

/// <summary>Finds a free name, so that a move never overwrites a file.</summary>
public static class NumberedName
{
    /// <summary>Returns the name itself when it is free, or else "name (2).txt", "name (3).txt" and so on.</summary>
    public static string Choose(string name, Func<string, bool> isTaken)
    {
        // A name such as ".settings" is all name and no extension.
        var dot = name.LastIndexOf('.');
        var (stem, extension) = dot > 0 ? (name[..dot], name[dot..]) : (name, "");

        var choice = name;
        for (var number = 2; isTaken(choice); number++)
        {
            choice = $"{stem} ({number}){extension}";
        }

        return choice;
    }
}
