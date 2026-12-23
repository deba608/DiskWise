namespace DiskWise.App.ViewModels;

/// <summary>One entry in the navigation list and the page it opens.</summary>
/// <param name="Content">The view model of the page, or null while the page is not built.</param>
/// <param name="OwnHeader">True when the page draws its own title.</param>
public sealed record PageItem(string Name, string Title, string Icon, string Description, object? Content = null,
    bool OwnHeader = false)
{
    // Screen readers fall back to this text for list items.
    public override string ToString() => Name;
}
