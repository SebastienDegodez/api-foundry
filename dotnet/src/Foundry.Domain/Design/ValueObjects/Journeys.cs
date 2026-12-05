namespace Foundry.Domain.Design;

/// <summary>
/// The journeys the traffic correlates, in the order their first session was observed, and what was not read.
/// </summary>
public sealed record Journeys
{
    public Journeys(IEnumerable<Journey> journeys, WorkflowOmissions omissions)
    {
        Items = [.. journeys];
        Omissions = omissions;
    }

    /// <summary>The journeys, in the order their first session was observed.</summary>
    public IReadOnlyList<Journey> Items { get; }

    public WorkflowOmissions Omissions { get; }

    public bool Equals(Journeys? other) =>
        other is not null && Items.SequenceEqual(other.Items) && Omissions.Equals(other.Omissions);

    public override int GetHashCode() => Items.Aggregate(Omissions.GetHashCode(), HashCode.Combine);
}
