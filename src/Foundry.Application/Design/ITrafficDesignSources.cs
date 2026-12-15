using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the read port of the traffic design use cases (field divergences E2.9-E2.11, flow binding E2.4, candidates E2.3,
/// coverage, consolidation, counts), read as data: the contracts of a team space, the table of its flows (the Microcks
/// labels and the mappings it binds them by), its exchanges and its path decisions.
/// The adapter forwards each read and owns no rule:
/// <see cref="FieldDivergenceLists"/> decides from what is read. The Microcks read throws
/// <c>MicrocksUnavailableException</c> while Microcks does not answer: the listing tolerates it.
/// </summary>
public interface ITrafficDesignSources
{
    ValueTask<TeamContracts> ContractsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken);

    ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken);

    ValueTask<MappedFlows> MappingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    ValueTask<IReadOnlyList<ObservedExchange>> ExchangesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    ValueTask<IReadOnlyList<PathPatternDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
