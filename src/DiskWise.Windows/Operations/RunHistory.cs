using System.Text.Json;
using DiskWise.Core.Operations;

namespace DiskWise.Windows.Operations;

public sealed class RunHistory : IRunHistory
{
    private readonly string _root;

    public RunHistory() : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DiskWise"))
    {
    }

    internal RunHistory(string root) => _root = root;

    private sealed record CleanResult(DateTime When, long Deleted, long Recycled, long Skipped);

    public Task RecordCleanAsync(long deleted, long recycled, long skipped) => Task.Run(() =>
    {
        var folder = Path.Combine(_root, "history");
        Directory.CreateDirectory(folder);
        using var stream = new FileStream(Path.Combine(folder, $"{Guid.NewGuid():N}.json"), FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(stream, new CleanResult(DateTime.Now, deleted, recycled, skipped));
    });

    public Task<IReadOnlyList<PastRun>> ReadAsync(CancellationToken token) =>
        Task.Run<IReadOnlyList<PastRun>>(() =>
        {
            var runs = new List<PastRun>();
            foreach (var folder in new[] { "journal", "history" })
            {
                var directory = Path.Combine(_root, folder);
                var organize = folder == "journal";
                if (!Directory.Exists(directory))
                {
                    continue;
                }

                foreach (var path in Directory.EnumerateFiles(directory, organize ? "*.jsonl" : "*.json"))
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
                        {
                            continue;
                        }

                        runs.Add(organize ? ReadMoves(path) : ReadClean(path));
                    }
                    catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
                    {
                        runs.Add(new(DateTime.MinValue, organize ? "Organize" : "Clean", "Could not read this run. Refresh to retry."));
                    }
                }
            }

            return runs.OrderByDescending(r => r.When).ToArray();
        }, token);

    private static PastRun ReadClean(string path)
    {
        var clean = JsonSerializer.Deserialize<CleanResult>(File.ReadAllText(path)) ?? throw new InvalidDataException();
        var message = $"Deleted {clean.Deleted:N0} · Recycled {clean.Recycled:N0} · Skipped or unconfirmed {clean.Skipped:N0}";
        if (clean.Deleted > 0)
        {
            message += ". Permanent deletion cannot be undone.";
        }

        if (clean.Recycled > 0)
        {
            message += " Restore recycled files from the Recycle Bin.";
        }

        return new(clean.When, "Clean", message,
            Counts: new(clean.Deleted + clean.Recycled, clean.Deleted, clean.Recycled, 0, clean.Skipped));
    }

    private static PastRun ReadMoves(string path)
    {
        using var journal = MoveJournal.OpenRead(path);
        var moves = journal.ReadMoves();
        var restored = moves.Where(m => m.Undoes.HasValue && m.WasMoved == true).Select(m => m.Undoes).ToHashSet();
        var original = moves.Where(m => m.Undoes is null).ToArray();
        var done = original.Where(m => m.WasMoved == true).ToArray();
        var remaining = done.Count(m => !restored.Contains(m.Id));
        var message = $"Moved {done.Length:N0} · Restored {done.Length - remaining:N0}";
        var requested = journal.Requested ?? original.Length;
        if (requested > done.Length)
        {
            message += $" · Skipped or unconfirmed {requested - done.Length:N0}";
        }

        var source = original.FirstOrDefault()?.From;
        if (source is not null)
        {
            message += Environment.NewLine + Path.GetDirectoryName(source);
        }

        return new(File.GetCreationTime(path), "Organize", message,
            remaining == 0 ? null : Path.GetFileNameWithoutExtension(path), Path.GetDirectoryName(source),
            new(done.Length, 0, 0, done.Length - remaining, Math.Max(0, requested - done.Length)));
    }
}
