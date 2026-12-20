using System.IO.Enumeration;
using System.Runtime.InteropServices;
using DiskWise.Core.Scanning;
using Microsoft.Win32.SafeHandles;

namespace DiskWise.Windows.Scanning;

/// <summary>Lists one folder. It reads the folder only, and never opens the files inside.</summary>
public static class FolderLister
{
    private const int BufferSize = 64 * 1024;

    // Tells the scanner not to enter a link whose real tag is unknown.
    private const uint UnknownLinkTag = uint.MaxValue;

    [ThreadStatic]
    private static byte[]? _buffer;

    public static FolderListing List(string path, CancellationToken cancellationToken)
    {
        // Opening the link itself means a folder swapped for a junction during the scan is not followed.
        using var folder = NativeMethods.CreateFile(
            ExactPath(path),
            NativeMethods.ListDirectory,
            FileShare.ReadWrite | FileShare.Delete,
            0,
            FileMode.Open,
            NativeMethods.BackupSemantics | NativeMethods.OpenReparsePoint,
            0);

        if (folder.IsInvalid)
        {
            return new([], StatusOf(Marshal.GetLastPInvokeError()), IsApproximate: false);
        }

        var buffer = _buffer ??= GC.AllocateUninitializedArray<byte>(BufferSize);
        var entries = new List<FolderEntry>();

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!NativeMethods.GetFileInformationByHandleEx(
                folder, NativeMethods.FileIdExtdDirectoryInfo, ref buffer[0], BufferSize))
            {
                var error = Marshal.GetLastPInvokeError();
                return error switch
                {
                    NativeMethods.NoMoreFiles => new(entries, ListingStatus.Complete, IsApproximate: false),
                    NativeMethods.FileNotFound when entries.Count == 0 =>
                        new(entries, ListingStatus.Complete, IsApproximate: false),
                    NativeMethods.InvalidFunction or NativeMethods.NotSupported or NativeMethods.InvalidParameter
                        or NativeMethods.InvalidLevel when entries.Count == 0 => ListSimple(path, cancellationToken),
                    _ => new(entries, ListingStatus.Unreadable, IsApproximate: false),
                };
            }

            ReadEntries(buffer, entries);
        }
    }

    /// <summary>Used on drives that cannot report allocated sizes, such as some USB sticks.</summary>
    public static FolderListing ListSimple(string path, CancellationToken cancellationToken)
    {
        var entries = new List<FolderEntry>();
        try
        {
            var options = new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false };
            var found = new FileSystemEnumerable<FolderEntry>(
                ExactPath(path),
                (ref FileSystemEntry entry) => new FolderEntry(
                    entry.FileName.ToString(),
                    entry.IsDirectory ? 0 : entry.Length,
                    entry.IsDirectory ? 0 : entry.Length,
                    entry.Attributes,
                    (entry.Attributes & FileAttributes.ReparsePoint) != 0 ? UnknownLinkTag : 0,
                    null),
                options);

            foreach (var entry in found)
            {
                cancellationToken.ThrowIfCancellationRequested();
                entries.Add(entry);
            }

            return new(entries, ListingStatus.Complete, IsApproximate: true);
        }
        catch (DirectoryNotFoundException)
        {
            return new(entries, ListingStatus.Missing, IsApproximate: true);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            return new(entries, ListingStatus.Unreadable, IsApproximate: true);
        }
    }

    // This form allows long paths and keeps names that end in a dot or space as they are.
    private static string ExactPath(string path) =>
        path.StartsWith(@"\\?\", StringComparison.Ordinal) ? path
        : path.StartsWith(@"\\", StringComparison.Ordinal) ? $@"\\?\UNC\{path[2..]}"
        : $@"\\?\{path}";

    private static ListingStatus StatusOf(int error) =>
        error is NativeMethods.FileNotFound or NativeMethods.PathNotFound
            ? ListingStatus.Missing
            : ListingStatus.Unreadable;

    private static void ReadEntries(ReadOnlySpan<byte> buffer, List<FolderEntry> entries)
    {
        while (true)
        {
            ref readonly var info = ref MemoryMarshal.AsRef<NativeMethods.DirectoryEntry>(buffer);
            var name = MemoryMarshal.Cast<byte, char>(
                buffer.Slice(Marshal.SizeOf<NativeMethods.DirectoryEntry>(), (int)info.FileNameLength));

            if (name is not "." and not "..")
            {
                entries.Add(new FolderEntry(
                    name.ToString(),
                    info.EndOfFile,
                    info.AllocationSize,
                    (FileAttributes)info.FileAttributes,
                    info.ReparsePointTag,
                    new UInt128(info.FileIdHigh, info.FileIdLow)));
            }

            if (info.NextEntryOffset == 0)
            {
                return;
            }

            buffer = buffer[(int)info.NextEntryOffset..];
        }
    }
}
