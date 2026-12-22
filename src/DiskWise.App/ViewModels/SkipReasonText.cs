using DiskWise.Core.Operations;

namespace DiskWise.App.ViewModels;

/// <summary>Says in plain words why a file was left alone.</summary>
public static class SkipReasonText
{
    public static string Format(SkipReason reason) => reason switch
    {
        SkipReason.Protected => "It is in a protected place, such as Windows, app data or a code project.",
        SkipReason.UnsafePath => "Its path could point to more than one place.",
        SkipReason.Link => "It is a link, or is reached through one.",
        SkipReason.OnlineOnly => "It is stored online only.",
        SkipReason.NotEmpty => "The folder still contains files.",
        SkipReason.NotAFile => "It is not a file.",
        SkipReason.Missing => "It is no longer there. Scan again to update the list.",
        SkipReason.Changed => "It changed after you chose it. Scan again to see the current version.",
        SkipReason.InUse => "Another program is using it. Close that program and try again.",
        SkipReason.AccessDenied => "Windows does not let you change it.",
        SkipReason.OutsideRule => "It is outside the folder being cleaned.",
        SkipReason.CannotRecycle => "It does not fit in the Recycle Bin, or the bin is turned off for this drive.",
        SkipReason.DestinationExists => "A file with that name is already there.",
        SkipReason.DifferentDrive => "It would have to move to another drive.",
        SkipReason.JournalFailed => "The move could not be recorded, so it was not made.",
        SkipReason.RecyclingUnavailable => "Moving files to the Recycle Bin is not available in this version yet.",
        SkipReason.ReplacedAndRecycled =>
            "Another file took its place just before, and Windows moved that file to the Recycle Bin. Restore it from the bin.",
        SkipReason.Unconfirmed => "Windows did not confirm the result. Check the file and the Recycle Bin.",
        _ => "Something went wrong.",
    };
}
