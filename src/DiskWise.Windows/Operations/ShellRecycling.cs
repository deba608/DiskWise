using System.Runtime.InteropServices;

namespace DiskWise.Windows.Operations;

/// <summary>
/// Asks Windows to recycle one file. It uses RecycleItem, which can only recycle or fail. The usual IFileOperation
/// deletes a file for good when it does not fit in the bin, or asks the user in a window that DiskWise does not control.
/// </summary>
internal static class ShellRecycling
{
    private const uint RecycleIfPossible = 0x80;
    private const uint FileSystemPath = 0x80058000;

    private static readonly Guid TransferHandler = new("d5e346a1-f753-4932-b403-4574800e2498");

    /// <summary>Must run on an STA thread. The caller finds out what happened by looking at the disk.</summary>
    /// <param name="isPlannedFile">Called with the path Windows is about to recycle, just before it does.</param>
    /// <returns>Where Windows says the recycled file is now, or null when it recycled nothing.</returns>
    public static string? TryRecycle(string path, Func<string, bool> isPlannedFile)
    {
        if (SHCreateItemFromParsingName(path, 0, typeof(IShellItem).GUID, out var item) < 0)
        {
            return null;
        }

        IShellItem? folder = null;
        object? source = null;
        IShellItem? recycled = null;
        try
        {
            if (item.GetParent(out folder) < 0
                || folder.BindToHandler(0, TransferHandler, typeof(ITransferSource).GUID, out source) < 0
                || ReadPath(item) is not { } chosen
                || !isPlannedFile(chosen))
            {
                return null;
            }

            ((ITransferSource)source).RecycleItem(item, null, RecycleIfPossible, out recycled);
            return recycled is null ? null : ReadPath(recycled);
        }
        finally
        {
            Release(recycled);
            Release(source);
            Release(folder);
            Release(item);
        }
    }

    private static string? ReadPath(IShellItem item)
    {
        if (item.GetDisplayName(FileSystemPath, out var name) < 0)
        {
            return null;
        }

        var path = Marshal.PtrToStringUni(name);
        Marshal.FreeCoTaskMem(name);
        return path;
    }

    private static void Release(object? comObject)
    {
        if (comObject is not null)
        {
            Marshal.FinalReleaseComObject(comObject);
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(string path, nint context, in Guid type, out IShellItem item);

    // Windows fixes the order of the methods below. Unused ones keep their place.

    [ComImport]
    [Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        [PreserveSig]
        int BindToHandler(nint context, in Guid handler, in Guid type, [MarshalAs(UnmanagedType.IUnknown)] out object result);

        [PreserveSig]
        int GetParent(out IShellItem parent);

        [PreserveSig]
        int GetDisplayName(uint form, out nint name);
    }

    [ComImport]
    [Guid("00adb003-bde9-45c6-8e29-d09f9353e108")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ITransferSource
    {
        [PreserveSig]
        int Advise(nint sink, out uint cookie);

        [PreserveSig]
        int Unadvise(uint cookie);

        [PreserveSig]
        int SetProperties(nint properties);

        [PreserveSig]
        int OpenItem(IShellItem item, uint flags, in Guid type, out nint result);

        [PreserveSig]
        int MoveItem(
            IShellItem item, IShellItem folder, [MarshalAs(UnmanagedType.LPWStr)] string name, uint flags, out IShellItem? moved);

        [PreserveSig]
        int RecycleItem(IShellItem item, IShellItem? bin, uint flags, out IShellItem? recycled);
    }
}
