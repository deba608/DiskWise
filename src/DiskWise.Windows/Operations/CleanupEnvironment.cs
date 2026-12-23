using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using DiskWise.Core.Cleanup;

namespace DiskWise.Windows.Operations;

internal static class CleanupEnvironment
{
    public static string Downloads()
    {
        var id = new Guid("374DE290-123F-4565-9164-39C4925E467B");
        if (SHGetKnownFolderPath(ref id, 0, 0, out var pointer) != 0)
        {
            return "";
        }

        try
        {
            return Marshal.PtrToStringUni(pointer) ?? "";
        }
        finally
        {
            Marshal.FreeCoTaskMem(pointer);
        }
    }

    public static bool Running(string name)
    {
        var processes = Process.GetProcessesByName(name);
        foreach (var process in processes)
        {
            process.Dispose();
        }

        return processes.Length > 0;
    }

    public static BinInfo? QueryBin()
    {
        var info = new QueryInfo { Size = Marshal.SizeOf<QueryInfo>() };
        return SHQueryRecycleBinW(null, ref info) == 0 && info.Count >= 0 && info.Bytes >= 0
            ? new(info.Count, info.Bytes) : null;
    }

    // 64-bit Windows expects the normal gap after Size. Packed fields make it refuse the request.
    [StructLayout(LayoutKind.Sequential)]
    private struct QueryInfo
    {
        public int Size;
        public long Bytes;
        public long Count;
    }

    [DllImport("shell32.dll")]
    private static extern int SHGetKnownFolderPath(ref Guid id, uint flags, nint token, out nint path);

    [DllImport("shell32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int SHQueryRecycleBinW(string? root, ref QueryInfo info);
}

public sealed class Exclusions : IExclusions
{
    private readonly string _path;

    public Exclusions() : this(Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "DiskWise", "exclusions.json"))
    {
    }

    internal Exclusions(string path) => _path = path;

    public IReadOnlyList<string> Load()
    {
        try
        {
            var paths = JsonSerializer.Deserialize<string[]>(File.ReadAllText(_path));
            return paths is not null && paths.All(IsValid) ? paths : throw new InvalidDataException();
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            return [];
        }
    }

    private static bool IsValid(string path) => !string.IsNullOrWhiteSpace(path)
        && (ExactPath.Parse(path) == path || (path.Length == 3 && char.IsAsciiLetter(path[0]) && path[1] == ':' && path[2] == '\\'));

    public void Save(IReadOnlyList<string> folders)
    {
        if (!folders.All(IsValid))
        {
            throw new InvalidDataException();
        }

        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var temp = _path + "." + Guid.NewGuid().ToString("N");
        using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, folders);
            stream.Flush(true);
        }

        File.Move(temp, _path, overwrite: true);
    }
}
