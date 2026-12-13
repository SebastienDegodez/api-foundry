namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="ListFieldDivergencesQuery"/> (E2.9, E2.10, E2.11): the listing of <see cref="FieldDivergenceLists"/>,
/// each contract the team space owns or shares compared field by field with the calls of its flows. Computed when read,
/// from the traffic kept: no score, no verdict (principle 7). Reads only.
/// </summary>
public sealed class ListFieldDivergencesUseCase(
    TrafficFlows flows, IObservedExchanges observedExchanges, IPathDecisionJournalGateway pathDecisions)
{
    public FieldDivergenceListViewModel Handle(ListFieldDivergencesQuery query) =>
        FieldDivergenceLists.Listed(flows, observedExchanges, pathDecisions, query.TeamSpaceId);
}
