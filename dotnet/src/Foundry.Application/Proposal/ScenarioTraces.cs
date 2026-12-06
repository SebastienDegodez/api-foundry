using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Listens to what a proposal tells and keeps the scenarios read, the references of its scenario items and of its notes
/// <c>UncoveredScenario</c> and <c>ScenarioWithoutExample</c>, and the scenarios traced, those of an item that would
/// leave: every item but a rejected or a withdrawn one (E1.3, E1.13, E4.3).
/// </summary>
internal sealed class ScenarioTraces : IProposalDescription
{
    /// <summary>The notes Test design submits for a scenario read but given no example.</summary>
    private static readonly HashSet<string> Untraced = [ProposalNote.UncoveredScenario, ProposalNote.ScenarioWithoutExample];

    private readonly HashSet<string> scenarios = [];
    private readonly HashSet<string> traced = [];

    public void Item(ReviewItemKey key, Provenance provenance, Decision decision)
    {
        var scenario = provenance.Scenario();
        if (scenario is null)
        {
            return;
        }

        scenarios.Add(scenario.Reference);
        if (decision.Leaves())
        {
            traced.Add(scenario.Reference);
        }
    }

    public void Notes(IReadOnlyList<ProposalNote> notes)
    {
        foreach (var note in notes.Where(note => Untraced.Contains(note.Reason)))
        {
            scenarios.UnionWith(note.Parameters);
        }
    }

    internal ScenarioTraceReportViewModel Report() => new(traced.Count, scenarios.Count);
}
