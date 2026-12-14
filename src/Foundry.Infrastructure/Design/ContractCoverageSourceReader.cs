using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's <see cref="IContractCoverageSources"/>: forwards each read to the port that serves it (the field divergence
/// sources for the contracts, the flows, the exchanges and the decisions; the path patterns for the paths and the
/// dictionaries; the observation window; the servers for the API keys). Translates, owns no rule.
/// </summary>
internal sealed class ContractCoverageSourceReader(
    ITrafficDesignSources divergences,
    IPathPatternSources patterns,
    IObservationWindows windows,
    IContractServers servers) : IContractCoverageSources
{
    public TeamContracts Contracts(TeamSpaceId teamSpaceId) => divergences.Contracts(teamSpaceId);

    public RestContract Read(ContractDocument document) => divergences.Read(document);

    public IReadOnlyList<ImportedApi> ImportedApis() => divergences.ImportedApis();

    public MappedFlows Mappings(TeamSpaceId teamSpaceId) => divergences.Mappings(teamSpaceId);

    public IReadOnlyList<ObservedExchange> Exchanges(TeamSpaceId teamSpaceId) => divergences.Exchanges(teamSpaceId);

    public IReadOnlyList<PathPatternDecided> Decisions(TeamSpaceId teamSpaceId) => divergences.Decisions(teamSpaceId);

    public IReadOnlyList<ObservedPath> Paths(TeamSpaceId teamSpaceId) => patterns.Paths(teamSpaceId);

    public IReadOnlyList<DictionaryValues> Dictionaries(TeamSpaceId teamSpaceId) => patterns.Dictionaries(teamSpaceId);

    public ObservationWindow Window(TeamSpaceId teamSpaceId) => windows.Of(teamSpaceId);

    public ValueTask<TeamContracts> ContractsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        divergences.ContractsAsync(teamSpaceId, cancellationToken);

    public ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken) =>
        divergences.ReadAsync(document, cancellationToken);

    public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
        divergences.ImportedApisAsync(cancellationToken);

    public ValueTask<MappedFlows> MappingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        divergences.MappingsAsync(teamSpaceId, cancellationToken);

    public ValueTask<IReadOnlyList<ObservedExchange>> ExchangesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        divergences.ExchangesAsync(teamSpaceId, cancellationToken);

    public ValueTask<IReadOnlyList<PathPatternDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        divergences.DecisionsAsync(teamSpaceId, cancellationToken);

    public ValueTask<IReadOnlyList<ObservedPath>> PathsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        patterns.PathsAsync(teamSpaceId, cancellationToken);

    public ValueTask<IReadOnlyList<DictionaryValues>> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        patterns.DictionariesAsync(teamSpaceId, cancellationToken);

    public ValueTask<ObservationWindow> WindowAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        windows.OfAsync(teamSpaceId, cancellationToken);

    public IReadOnlyList<string> QueryKeysOf(ContractDocument document) => servers.QueryKeysOf(document);
}
