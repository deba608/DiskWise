using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DiskWise.Core.Operations;

namespace DiskWise.Windows.Operations;

internal interface IMoveJournal : IDisposable
{
    void Begin(int count) { }

    /// <summary>Returns only once the line is safely on the disk.</summary>
    /// <param name="undoes">The earlier move that this one reverses, or null.</param>
    void AddPlanned(int id, string from, string to, FileIdentity identity, int? undoes);

    /// <param name="wasMoved">Null when the file was found at neither path.</param>
    void AddResult(int id, bool? wasMoved);
}

/// <summary>One planned move from the journal, together with its result when there is one.</summary>
internal sealed record JournalMove(int Id, string From, string To, FileIdentity Identity, int? Undoes)
{
    public bool HasResult { get; init; }

    public bool? WasMoved { get; init; }
}

/// <summary>The moves of one run, one JSON object per line. Lines are only ever added.</summary>
internal sealed class MoveJournal : IMoveJournal
{
    private const string Planned = "planned";
    private const string Result = "result";

    private readonly FileStream _file;

    public int? Requested { get; private set; }

    public void Begin(int count) => Write(new Line("run", 0) { Requested = count });

    private MoveJournal(FileStream file) => _file = file;

    public static MoveJournal OpenRead(string path) => new(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read));

    public static MoveJournal Create(string folder, string runId)
    {
        Directory.CreateDirectory(folder);
        return new(Open(PathOf(folder, runId), FileMode.CreateNew));
    }

    /// <summary>Opens an earlier journal. Fails while another running copy of the app is using it.</summary>
    public static MoveJournal Reopen(string path)
    {
        var file = Open(path, FileMode.Open);
        if (file.Length > 0)
        {
            // The app may have stopped in the middle of a line. Ending it keeps the next line readable.
            file.Seek(-1, SeekOrigin.End);
            if (file.ReadByte() != '\n')
            {
                file.WriteByte((byte)'\n');
            }
        }

        return new(file);
    }

    public static string PathOf(string folder, string runId) => Path.Combine(folder, $"{runId}.jsonl");

    public IReadOnlyList<JournalMove> ReadMoves()
    {
        var moves = new Dictionary<int, JournalMove>();
        _file.Seek(0, SeekOrigin.Begin);
        using (var reader = new StreamReader(_file, Encoding.UTF8, false, -1, leaveOpen: true))
        {
            while (reader.ReadLine() is { } text)
            {
                if (Parse(text) is not { } line)
                {
                    continue;
                }

                if (line.Type == "run")
                {
                    Requested = line.Requested;
                }
                else if (line is { Type: Planned, From: not null, To: not null })
                {
                    moves[line.Id] = new(line.Id, line.From, line.To, line.Identity, line.Undoes);
                }
                else if (line.Type == Result && moves.TryGetValue(line.Id, out var move))
                {
                    moves[line.Id] = move with { HasResult = true, WasMoved = line.WasMoved };
                }
            }
        }

        _file.Seek(0, SeekOrigin.End);
        return [.. moves.Values.OrderBy(m => m.Id)];
    }

    public void AddPlanned(int id, string from, string to, FileIdentity identity, int? undoes) => Write(new Line(Planned, id)
    {
        From = from,
        To = to,
        Volume = identity.Volume,
        FileId = identity.FileId.ToString("x", CultureInfo.InvariantCulture),
        Size = identity.Size,
        LastWriteTime = identity.LastWriteTime,
        Undoes = undoes,
    });

    public void AddResult(int id, bool? wasMoved) => Write(new Line(Result, id) { WasMoved = wasMoved });

    public void Dispose() => _file.Dispose();

    private static FileStream Open(string path, FileMode mode) => new(path, mode, FileAccess.ReadWrite, FileShare.Read);

    // A plan that cannot be read was never finished, so its move was never started.
    private static Line? Parse(string text)
    {
        try
        {
            return text.Length == 0 ? null : JsonSerializer.Deserialize<Line>(text);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private void Write(Line line)
    {
        _file.Write(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(line) + "\n"));
        _file.Flush(flushToDisk: true);
    }

    private sealed record Line(string Type, int Id)
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? Requested { get; init; }

        public string? From { get; init; }

        public string? To { get; init; }

        public ulong Volume { get; init; }

        public string? FileId { get; init; }

        public long Size { get; init; }

        public long LastWriteTime { get; init; }

        public int? Undoes { get; init; }

        public bool? WasMoved { get; init; }

        [JsonIgnore]
        public FileIdentity Identity => new(
            Volume,
            UInt128.TryParse(FileId, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var id) ? id : default,
            Size,
            LastWriteTime);
    }
}
