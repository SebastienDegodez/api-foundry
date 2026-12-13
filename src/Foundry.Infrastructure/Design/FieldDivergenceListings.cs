using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's <see cref="IFieldDivergenceLists"/>: reads the traffic and the contracts through the ports the listing
/// needs, then delegates to <see cref="FieldDivergenceLists"/>. Owns no rule.
/// </summary>
internal sealed class FieldDivergenceListings(
    TrafficFlows flows, IObservedExchanges observedExchanges, IPathDecisionJournalGateway pathDecisions) : IFieldDivergenceLists
{
    public FieldDivergenceListViewModel Listed(TeamSpaceId teamSpaceId) =>
        FieldDivergenceLists.Listed(flows, observedExchanges, pathDecisions, teamSpaceId);
}
