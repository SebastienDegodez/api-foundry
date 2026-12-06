namespace Foundry.Domain.Design;

/// <summary>
/// The journeys the traffic correlates, in the order their first session was observed, and what was not read.
/// </summary>
public sealed class Journeys
{
    public Journeys(IEnumerable<Journey> journeys, WorkflowOmissions omissions)
    {
        Items = [.. journeys];
        Omissions = omissions;
    }

    /// <summary>The journeys, in the order their first session was observed.</summary>
    public IReadOnlyList<Journey> Items { get; }

    public WorkflowOmissions Omissions { get; }
}
