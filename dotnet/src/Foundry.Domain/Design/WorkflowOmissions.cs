namespace Foundry.Domain.Design;

/// <summary>What was not read, each kind counted once, only when something was left.</summary>
public sealed record WorkflowOmissions
{
    public WorkflowOmissions(IEnumerable<WorkflowOmission> omissions) =>
        Omissions = [.. omissions.Where(omission => omission.Count > 0)];

    public IReadOnlyList<WorkflowOmission> Omissions { get; }

    public bool Equals(WorkflowOmissions? other) => other is not null && Omissions.SequenceEqual(other.Omissions);

    public override int GetHashCode() => Omissions.Aggregate(0, HashCode.Combine);
}
