using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's <see cref="IPathPatternSources"/>: reads the team's contracts, exchanges and dictionaries through their
/// ports and hands the contracts to the pure static <see cref="TeamRestContracts"/>. Translates, owns no rule.
/// </summary>
internal sealed class PathPatternSourceReader(
    ITeamContractSources teamContracts,
    IContractReaderGateway contractReader,
    IObservedExchanges observedExchanges,
    ITeamDictionaries dictionaries) : IPathPatternSources
{
    public TeamRestContracts.Read Contracts(TeamSpaceId teamSpaceId) =>
        TeamRestContracts.Of(teamContracts.Of(teamSpaceId), contractReader.Read);

    public IReadOnlyList<ObservedPath> Paths(TeamSpaceId teamSpaceId) =>
        [.. observedExchanges.List(teamSpaceId).Select(exchange => new ObservedPath(exchange.Path))];

    public IReadOnlyList<DictionaryValues> Dictionaries(TeamSpaceId teamSpaceId) => dictionaries.Of(teamSpaceId);
}
