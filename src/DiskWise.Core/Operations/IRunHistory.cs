namespace DiskWise.Core.Operations;

/// <summary>How many files a run changed. Done includes files that were restored later.</summary>
public sealed record RunCounts(long Done, long Permanent, long Recycled, long Restored, long Skipped);

/// <param name="Counts">Null when the saved run could not be read.</param>
public sealed record PastRun(DateTime When, string Type, string Result, string? RunId = null, string? Source = null,
    RunCounts? Counts = null)
{
    public bool CanUndo => RunId is not null;

    public override string ToString() => $"{Type}, {When:g}, {Result}";
}

public interface IRunHistory
{
    Task<IReadOnlyList<PastRun>> ReadAsync(CancellationToken token);
    Task RecordCleanAsync(long deleted, long recycled, long skipped);
}
