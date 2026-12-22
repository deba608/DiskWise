namespace DiskWise.Core.Operations;

/// <summary>Why a file was left alone.</summary>
public enum SkipReason
{
    /// <summary>The path cannot be used safely.</summary>
    UnsafePath,
    Protected,

    /// <summary>The file, or a folder above it, is a link to somewhere else.</summary>
    Link,
    OnlineOnly,
    NotAFile,
    NotEmpty,
    Missing,
    Changed,
    InUse,
    AccessDenied,

    /// <summary>The file is outside the folder named by the cleanup rule.</summary>
    OutsideRule,
    CannotRecycle,
    DestinationExists,
    DifferentDrive,
    JournalFailed,

    /// <summary>The action ended, but its result could not be confirmed.</summary>
    Unconfirmed,

    /// <summary>
    /// Another file took this one's place just before Windows recycled it, so Windows recycled that file instead.
    /// Its name was taken again, so it could not be put back and is still in the Recycle Bin.
    /// </summary>
    ReplacedAndRecycled,

    /// <summary>Recycling is turned off in this version.</summary>
    RecyclingUnavailable,
    Failed,
}
