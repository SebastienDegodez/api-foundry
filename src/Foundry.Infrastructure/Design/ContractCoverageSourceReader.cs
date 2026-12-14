using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's <see cref="IContractCoverageSources"/>: forwards each read to the port that serves it (the path patterns,
/// the field divergence sources, the observation window and the servers). Translates, owns no rule.
/// </summary>
internal sealed class ContractCoverageSourceReader(
    IFieldDivergenceSources divergences,
    IPathPatternSources patterns,
    IObservationWindows windows,
    IContractServers servers) : IContractCoverageSources
{
    public TeamContracts Contracts(TeamSpaceId teamSpaceId) => patterns.Contracts(teamSpaceId);

    public RestContract Read(ContractDocument document) => patterns.Read(document);

    public IReadOnlyList<ObservedPath> Paths(TeamSpaceId teamSpaceId) => patterns.Paths(teamSpaceId);

    public IReadOnlyList<DictionaryValues> Dictionaries(TeamSpaceId teamSpaceId) => patterns.Dictionaries(teamSpaceId);

    public IReadOnlyList<ImportedApi> ImportedApis() => divergences.ImportedApis();

    public MappedFlows Mappings(TeamSpaceId teamSpaceId) => divergences.Mappings(teamSpaceId);

    public IReadOnlyList<ObservedExchange> Exchanges(TeamSpaceId teamSpaceId) => divergences.Exchanges(teamSpaceId);

    public IReadOnlyList<PathPatternDecided> Decisions(TeamSpaceId teamSpaceId) => divergences.Decisions(teamSpaceId);

    public ObservationWindow Window(TeamSpaceId teamSpaceId) => windows.Of(teamSpaceId);

    public IReadOnlyList<string> QueryKeysOf(ContractDocument document) => servers.QueryKeysOf(document);
}
