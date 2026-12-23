using DiskWise.Core.Operations;

namespace DiskWise.App.ViewModels;

/// <summary>One past run, in plain words.</summary>
public sealed class HistoryRow(PastRun run)
{
    public PastRun Run => run;

    private bool IsClean => run.Type == "Clean";

    public string Icon => run.Counts is null ? "\uE7BA" : IsClean ? "\uEA99" : "\uE8B7";

    public string Title => run.Counts is { } counts
        ? $"{(IsClean ? "Cleaned" : "Organized")} {counts.Done:N0} {(counts.Done == 1 ? "file" : "files")}"
        : "Could not read this run";

    // The date of an unreadable run is unknown.
    public string When => run.Counts is null ? "" : $"{run.When:g}";

    public string Details => run.Counts is { } counts
        ? string.Join(" · ", new[]
        {
            Part(counts.Permanent, "permanent"),
            Part(counts.Recycled, "in the Recycle Bin"),
            Part(counts.Restored, "restored"),
            Part(counts.Skipped, "skipped or unconfirmed"),
            run.Source,
        }.Where(part => !string.IsNullOrEmpty(part)))
        : run.Result;

    private static string? Part(long count, string what) => count == 0 ? null : $"{count:N0} {what}";

    // Read aloud by screen readers.
    public override string ToString() => string.Join(", ", new[] { Title, When, Details }.Where(t => t.Length > 0));
}
