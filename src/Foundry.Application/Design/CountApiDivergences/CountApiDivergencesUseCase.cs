using Foundry.Domain.Design;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="CountApiDivergencesQuery"/> (FR-102, NFR-02, E2.6, EP-001-S10): published to the catalogue, which
/// reads it through an adapter of its own port.
/// </summary>
public sealed class CountApiDivergencesUseCase(
    IReplicaTrafficCountsRepository counts,
    IDivergenceDecisionJournalGateway journal,
    DivergenceDecisionsBound bound)
{
    public IReadOnlyList<ApiDivergenceCount> Handle(CountApiDivergencesQuery query)
    {
        _ = (counts, journal, bound, query);
        return [];
    }
}
