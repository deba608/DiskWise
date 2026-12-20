using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace DiskWise.Windows.Scanning;

internal static class NativeMethods
{
    public const uint ListDirectory = 0x1;
    public const uint OpenReparsePoint = 0x00200000;
    public const uint BackupSemantics = 0x02000000;
    public const int FileIdExtdDirectoryInfo = 19;

    public const int InvalidFunction = 1;
    public const int FileNotFound = 2;
    public const int PathNotFound = 3;
    public const int NoMoreFiles = 18;
    public const int NotSupported = 50;
    public const int InvalidParameter = 87;
    public const int InvalidLevel = 124;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateFileW", SetLastError = true)]
    public static extern SafeFileHandle CreateFile(
        string name, uint access, FileShare share, nint security, FileMode mode, uint flags, nint template);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetFileInformationByHandleEx(
        SafeFileHandle file, int informationClass, ref byte buffer, int bufferSize);

    /// <summary>FILE_ID_EXTD_DIR_INFO. The file name follows directly after it.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct DirectoryEntry
    {
        public uint NextEntryOffset;
        public uint FileIndex;
        public long CreationTime;
        public long LastAccessTime;
        public long LastWriteTime;
        public long ChangeTime;
        public long EndOfFile;
        public long AllocationSize;
        public uint FileAttributes;
        public uint FileNameLength;
        public uint EaSize;
        public uint ReparsePointTag;
        public ulong FileIdLow;
        public ulong FileIdHigh;
    }
}
