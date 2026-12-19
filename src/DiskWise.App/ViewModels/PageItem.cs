namespace DiskWise.App.ViewModels;

/// <summary>One entry in the navigation list and the page it opens.</summary>
public sealed record PageItem(string Name, string Title, string Icon, string Description)
{
    // Screen readers fall back to this text for list items.
    public override string ToString() => Name;
}
