using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the read port of the traffic design use cases (field divergences E2.9-E2.11, flow binding E2.4, candidates E2.3,
/// coverage, consolidation, counts), read as data: the contracts of a team space, the table of its flows (the Microcks
/// labels and the mappings it binds them by), its exchanges and its path decisions.
/// The synchronous reads stay for the callers that are still synchronous; an adapter never blocks on a Task. The adapter forwards each read and owns no rule:
/// <see cref="FieldDivergenceLists"/> decides from what is read. The Microcks read throws
/// <c>MicrocksUnavailableException</c> while Microcks does not answer: the listing tolerates it.
/// </summary>
public interface ITrafficDesignSources
{
    /// <summary>The contracts of the team space as its sources read them, and the sources that did not answer.</summary>
    TeamContracts Contracts(TeamSpaceId teamSpaceId);

    /// <summary>Reads one contract document as a REST contract; throws when it cannot be read.</summary>
    RestContract Read(ContractDocument document);

    /// <summary>The APIs Microcks imported, each with its labels.</summary>
    IReadOnlyList<ImportedApi> ImportedApis();

    /// <summary>The mapping lines of the team space's <c>.foundry/mappings.yaml</c>.</summary>
    MappedFlows Mappings(TeamSpaceId teamSpaceId);

    /// <summary>The exchanges the team space keeps, in arrival order.</summary>
    IReadOnlyList<ObservedExchange> Exchanges(TeamSpaceId teamSpaceId);

    /// <summary>The path decisions the team space's journal holds, in the order they were kept.</summary>
    IReadOnlyList<PathPatternDecided> Decisions(TeamSpaceId teamSpaceId);

    /// <summary>Async twin of <see cref="Contracts"/>.</summary>
    ValueTask<TeamContracts> ContractsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="Read"/>.</summary>
    ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="ImportedApis"/>.</summary>
    ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="Mappings"/>.</summary>
    ValueTask<MappedFlows> MappingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="Exchanges"/>.</summary>
    ValueTask<IReadOnlyList<ObservedExchange>> ExchangesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="Decisions"/>.</summary>
    ValueTask<IReadOnlyList<PathPatternDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
