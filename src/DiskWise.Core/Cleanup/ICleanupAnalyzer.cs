using DiskWise.Core.Operations;

namespace DiskWise.Core.Cleanup;

public sealed record CleanupItem(PlannedFile File, CleanupFolder? Folder)
{
    public string Path => File.Path;
    public string Size => SizeText.Format(File.Identity.Size);

    public override string ToString() => $"{Path}, {Size}";
}

public sealed record BinInfo(long Count, long Bytes);

public sealed record CleanupGroup(CleanupRule Rule, IReadOnlyList<CleanupItem> Items, string? Note, BinInfo? Bin = null)
{
    public long Count => Bin?.Count ?? Items.Count;
    public long Bytes { get; } = Bin?.Bytes ?? Items.Sum(i => i.File.Identity.Size);
}

public interface ICleanupAnalyzer
{
    Task<IReadOnlyList<CleanupGroup>> AnalyzeAsync(
        IReadOnlyList<string> excluded, IProgress<string> progress, CancellationToken token);

    bool IsRunning(CleanupRule rule);
}

public interface IExclusions
{
    IReadOnlyList<string> Load();
    void Save(IReadOnlyList<string> folders);
}
