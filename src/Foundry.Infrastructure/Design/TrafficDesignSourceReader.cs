using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's <see cref="ITrafficDesignSources"/>: forwards each read to the port that serves it. Translates, owns no rule.
/// </summary>
internal sealed class TrafficDesignSourceReader(
    ITeamContractSources teamContracts,
    IContractReaderGateway contractReader,
    IMicrocksContractsGateway microcks,
    ITrafficMappings mappings,
    IObservedExchanges observedExchanges,
    IPathDecisionJournalGateway pathDecisions) : ITrafficDesignSources
{
    public TeamContracts Contracts(TeamSpaceId teamSpaceId) => teamContracts.Of(teamSpaceId);

    public RestContract Read(ContractDocument document) => contractReader.Read(document);

    public IReadOnlyList<ImportedApi> ImportedApis() => microcks.ImportedApis();

    public MappedFlows Mappings(TeamSpaceId teamSpaceId) => mappings.Of(teamSpaceId);

    public IReadOnlyList<ObservedExchange> Exchanges(TeamSpaceId teamSpaceId) => observedExchanges.List(teamSpaceId);

    public IReadOnlyList<PathPatternDecided> Decisions(TeamSpaceId teamSpaceId) => pathDecisions.Decisions(teamSpaceId);

    public ValueTask<TeamContracts> ContractsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        teamContracts.OfAsync(teamSpaceId, cancellationToken);

    public ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken) =>
        contractReader.ReadAsync(document, cancellationToken);

    public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
        microcks.ImportedApisAsync(cancellationToken);

    public ValueTask<MappedFlows> MappingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        mappings.OfAsync(teamSpaceId, cancellationToken);

    public ValueTask<IReadOnlyList<ObservedExchange>> ExchangesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        observedExchanges.ListAsync(teamSpaceId, cancellationToken);

    public ValueTask<IReadOnlyList<PathPatternDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        pathDecisions.DecisionsAsync(teamSpaceId, cancellationToken);
}
