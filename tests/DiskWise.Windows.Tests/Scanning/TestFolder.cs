using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DiskWise.Windows.Tests.Scanning;

/// <summary>A new temporary folder that is removed after the test.</summary>
internal sealed class TestFolder : IDisposable
{
    public string Path { get; } = LongPath(Directory.CreateTempSubdirectory("DiskWiseTest-").FullName);

    /// <summary>Creates a file. The content is random, so compression cannot change its size on disk.</summary>
    public string File(string relativePath, int size = 65536)
    {
        var path = $@"\\?\{Path}\{relativePath}";
        Directory.CreateDirectory(path[..path.LastIndexOf('\\')]);
        var content = new byte[size];
        Random.Shared.NextBytes(content);
        System.IO.File.WriteAllBytes(path, content);
        return path;
    }

    // The temporary folder can be given in its short form, such as RUNNER~1, which safety checks refuse.
    private static string LongPath(string path)
    {
        var buffer = new char[1024];
        var length = GetLongPathName(path, buffer, buffer.Length);
        return length > 0 && length < buffer.Length ? new string(buffer, 0, length) : path;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetLongPathNameW")]
    private static extern int GetLongPathName(string path, char[] buffer, int length);

    public static void Run(string program, params string[] arguments)
    {
        var start = new ProcessStartInfo(program) { CreateNoWindow = true, RedirectStandardOutput = true };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        Assert.Equal(0, process.ExitCode);
    }

    public void Dispose()
    {
        // Remove junctions first, on their own, so the recursive delete can never reach what they point to.
        var options = new EnumerationOptions { AttributesToSkip = 0, RecurseSubdirectories = false };
        var waiting = new Stack<DirectoryInfo>([new DirectoryInfo(Path)]);
        while (waiting.TryPop(out var folder))
        {
            foreach (var child in folder.EnumerateDirectories("*", options))
            {
                if (child.LinkTarget is null)
                {
                    waiting.Push(child);
                }
                else
                {
                    Directory.Delete(child.FullName);
                }
            }
        }

        Directory.Delete($@"\\?\{Path}", recursive: true);
    }
}
