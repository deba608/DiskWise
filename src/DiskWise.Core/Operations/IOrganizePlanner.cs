namespace DiskWise.Core.Operations;

public sealed record OrganizeRow(string Name, PlannedMove? Move, string Note, SkipReason? Problem = null);

public sealed record OrganizationPlan(IReadOnlyList<OrganizeRow> Rows, SkipReason? Problem = null);

public interface IOrganizePlanner
{
    string Downloads { get; }
    string Desktop { get; }
    Task<OrganizationPlan> PreviewAsync(string folder, CancellationToken token);
}
