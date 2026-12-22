namespace DiskWise.Core.Operations;

public sealed record PastRun(DateTime When, string Type, string Result, string? RunId = null, string? Source = null)
{
    public bool CanUndo => RunId is not null;

    public override string ToString() => $"{Type}, {When:g}, {Result}";
}

public interface IRunHistory
{
    Task<IReadOnlyList<PastRun>> ReadAsync(CancellationToken token);
    Task RecordCleanAsync(long deleted, long recycled, long skipped);
}
