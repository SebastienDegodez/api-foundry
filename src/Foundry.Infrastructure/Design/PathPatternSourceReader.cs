using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's <see cref="IPathPatternSources"/>: forwards each read to its port (the team's contracts, the contract
/// reader, its exchanges and its dictionaries). Translates, owns no rule.
/// </summary>
internal sealed class PathPatternSourceReader(
    ITeamContractSources teamContracts,
    IContractReaderGateway contractReader,
    IObservedExchanges observedExchanges,
    ITeamDictionaries dictionaries) : IPathPatternSources
{
    public TeamContracts Contracts(TeamSpaceId teamSpaceId) => teamContracts.Of(teamSpaceId);

    public RestContract Read(ContractDocument document) => contractReader.Read(document);

    public IReadOnlyList<ObservedPath> Paths(TeamSpaceId teamSpaceId) =>
        [.. observedExchanges.List(teamSpaceId).Select(exchange => new ObservedPath(exchange.Path))];

    public IReadOnlyList<DictionaryValues> Dictionaries(TeamSpaceId teamSpaceId) => dictionaries.Of(teamSpaceId);

    public ValueTask<TeamContracts> ContractsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        teamContracts.OfAsync(teamSpaceId, cancellationToken);

    public ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken) =>
        contractReader.ReadAsync(document, cancellationToken);

    public async ValueTask<IReadOnlyList<ObservedPath>> PathsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        [.. (await observedExchanges.ListAsync(teamSpaceId, cancellationToken)).Select(exchange => new ObservedPath(exchange.Path))];

    public ValueTask<IReadOnlyList<DictionaryValues>> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        dictionaries.OfAsync(teamSpaceId, cancellationToken);
}
