using System.Runtime.InteropServices;
using DiskWise.Core.Operations;
using DiskWise.Core.Scanning;
using DiskWise.Windows.Scanning;
using Microsoft.Win32.SafeHandles;

namespace DiskWise.Windows.Operations;

/// <summary>Windows calls for checking and changing one opened file. Links are opened, never followed.</summary>
internal static class NativeFile
{
    public const uint ReadAttributes = 0x80;
    public const uint DeleteAccess = 0x00010000;

    private const int BasicInfoClass = 0;
    private const int StandardInfoClass = 1;
    private const int RenameInfoClass = 3;
    private const int DispositionInfoClass = 4;
    private const int AttributeTagInfoClass = 9;
    private const int IdInfoClass = 18;

    private const int AccessDenied = 5;
    private const int SharingViolation = 32;
    private const int LockViolation = 33;
    private const int DifferentDevice = 17;
    private const int DirectoryNotEmpty = 145;
    private const int FileExists = 80;
    private const int AlreadyExists = 183;

    /// <summary>Opens a file or folder to read facts about it, not its contents.</summary>
    public static SafeFileHandle OpenForChecking(string plainPath) =>
        Open(plainPath, ReadAttributes, FileShare.ReadWrite | FileShare.Delete);

    public static SafeFileHandle Open(string plainPath, uint access, FileShare share) => NativeMethods.CreateFile(
        ExactPath.ForWindows(plainPath), access, share, 0, FileMode.Open,
        NativeMethods.BackupSemantics | NativeMethods.OpenReparsePoint, 0);

    public static SkipReason LastProblem() => ToReason(Marshal.GetLastPInvokeError());

    public static SkipReason ToReason(int error) => error switch
    {
        NativeMethods.FileNotFound or NativeMethods.PathNotFound => SkipReason.Missing,
        DirectoryNotEmpty => SkipReason.NotEmpty,
        AccessDenied => SkipReason.AccessDenied,
        SharingViolation or LockViolation => SkipReason.InUse,
        FileExists or AlreadyExists => SkipReason.DestinationExists,
        DifferentDevice => SkipReason.DifferentDrive,
        _ => SkipReason.Failed,
    };

    /// <summary>Attributes and link type. The other fields are empty.</summary>
    public static FolderEntry? ReadKind(SafeFileHandle file) =>
        TryRead<AttributeTagInfo>(file, AttributeTagInfoClass, out var info)
            ? new FolderEntry("", 0, 0, (FileAttributes)info.Attributes, info.ReparseTag, null)
            : null;

    /// <summary>Returns null on drives that cannot identify files, such as some USB sticks.</summary>
    public static FileIdentity? ReadIdentity(SafeFileHandle file) =>
        TryRead<IdInfo>(file, IdInfoClass, out var id)
        && TryRead<StandardInfo>(file, StandardInfoClass, out var size)
        && TryRead<BasicInfo>(file, BasicInfoClass, out var times)
            ? new FileIdentity(id.Volume, new UInt128(id.High, id.Low), size.EndOfFile, times.LastWriteTime)
            : null;

    /// <summary>Where the opened file really is, in plain form, or null when Windows cannot say.</summary>
    public static string? ReadRealPath(SafeFileHandle file)
    {
        var buffer = new char[32768];
        var length = GetFinalPathNameByHandle(file, buffer, buffer.Length, 0);
        return length > 0 && length < buffer.Length ? ExactPath.Parse(new string(buffer, 0, length)) : null;
    }

    /// <summary>Marks the opened file for deletion. Needs <see cref="DeleteAccess"/>. Returns the problem, or null.</summary>
    public static SkipReason? TryDelete(SafeFileHandle file)
    {
        byte delete = 1;
        return SetFileInformationByHandle(file, DispositionInfoClass, ref delete, sizeof(byte)) ? null : LastProblem();
    }

    /// <summary>
    /// Moves the opened file on the same drive. Fails if the new path is taken, even at the last moment.
    /// Needs <see cref="DeleteAccess"/>. Returns the problem, or null.
    /// </summary>
    public static SkipReason? TryRename(SafeFileHandle file, string plainDestination)
    {
        // FILE_RENAME_INFO: a flag and a folder handle that both stay zero, then the length and the name.
        const int LengthAt = 16;
        const int NameAt = 20;
        var name = MemoryMarshal.AsBytes(ExactPath.ForWindows(plainDestination).AsSpan());
        var buffer = new byte[NameAt + name.Length + sizeof(char)];
        BitConverter.TryWriteBytes(buffer.AsSpan(LengthAt), name.Length);
        name.CopyTo(buffer.AsSpan(NameAt));
        return SetFileInformationByHandle(file, RenameInfoClass, ref buffer[0], buffer.Length) ? null : LastProblem();
    }

    private static bool TryRead<T>(SafeFileHandle file, int informationClass, out T value)
        where T : unmanaged
    {
        value = default;
        var bytes = MemoryMarshal.AsBytes(new Span<T>(ref value));
        return NativeMethods.GetFileInformationByHandleEx(file, informationClass, ref bytes[0], bytes.Length);
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetFileInformationByHandle(
        SafeFileHandle file, int informationClass, ref byte buffer, int bufferSize);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetFinalPathNameByHandleW", SetLastError = true)]
    private static extern int GetFinalPathNameByHandle(SafeFileHandle file, char[] path, int length, uint flags);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetShortPathNameW", SetLastError = true)]
    public static extern int GetShortPathName(string path, char[] buffer, int length);

    [StructLayout(LayoutKind.Sequential)]
    private struct AttributeTagInfo
    {
        public uint Attributes;
        public uint ReparseTag;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BasicInfo
    {
        public long CreationTime;
        public long LastAccessTime;
        public long LastWriteTime;
        public long ChangeTime;
        public uint Attributes;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StandardInfo
    {
        public long AllocationSize;
        public long EndOfFile;
        public uint Links;
        public byte DeletePending;
        public byte IsDirectory;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IdInfo
    {
        public ulong Volume;
        public ulong Low;
        public ulong High;
    }
}
