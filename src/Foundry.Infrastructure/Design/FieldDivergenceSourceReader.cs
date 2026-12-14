using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's <see cref="IFieldDivergenceSources"/>: forwards each read to the port that serves it. Translates, owns no rule.
/// </summary>
internal sealed class FieldDivergenceSourceReader(
    ITeamContractSources teamContracts,
    IContractReaderGateway contractReader,
    IMicrocksContractsGateway microcks,
    ITrafficMappings mappings,
    IObservedExchanges observedExchanges,
    IPathDecisionJournalGateway pathDecisions) : IFieldDivergenceSources
{
    public TeamContracts Contracts(TeamSpaceId teamSpaceId) => teamContracts.Of(teamSpaceId);

    public RestContract Read(ContractDocument document) => contractReader.Read(document);

    public IReadOnlyList<ImportedApi> ImportedApis() => microcks.ImportedApis();

    public MappedFlows Mappings(TeamSpaceId teamSpaceId) => mappings.Of(teamSpaceId);

    public IReadOnlyList<ObservedExchange> Exchanges(TeamSpaceId teamSpaceId) => observedExchanges.List(teamSpaceId);

    public IReadOnlyList<PathPatternDecided> Decisions(TeamSpaceId teamSpaceId) => pathDecisions.Decisions(teamSpaceId);
}
