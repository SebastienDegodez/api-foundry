namespace Foundry.Domain.Proposal;

/// <summary>
/// Where a review item is traced from, the review's « Traced from »: the scenario it comes from, if any (E1.3), and
/// the observed calls it stands for, if any (E2.16).
/// </summary>
public sealed record TraceSource(ScenarioProvenance? Scenario, RepresentedCalls? Calls)
{
    public static TraceSource Of(ScenarioProvenance? scenario)
    {
        return new TraceSource(scenario, null);
    }
}
