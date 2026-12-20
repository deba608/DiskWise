using DiskWise.Core.Scanning;

namespace DiskWise.Windows.Scanning;

public enum ListingStatus
{
    Complete,

    /// <summary>The folder could not be read, or only in part.</summary>
    Unreadable,

    /// <summary>The folder no longer exists.</summary>
    Missing,
}

/// <param name="IsApproximate">True when only logical sizes are known.</param>
public sealed record FolderListing(IReadOnlyList<FolderEntry> Entries, ListingStatus Status, bool IsApproximate);
