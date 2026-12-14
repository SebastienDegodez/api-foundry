using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The async reads the path patterns of a team space are named from, held as functions so that no port is held: its
/// journal first, then its contracts, its paths and its dictionaries (one that cannot be read counts as none), handed to
/// <see cref="PathPatternCatalogs"/>, which decides. Reads only.
/// </summary>
internal sealed record PathReads(
    Func<TeamSpaceId, CancellationToken, ValueTask<TeamContracts>> Contracts,
    Func<ContractDocument, CancellationToken, ValueTask<RestContract>> Read,
    Func<TeamSpaceId, CancellationToken, ValueTask<IReadOnlyList<ObservedPath>>> Paths,
    Func<TeamSpaceId, CancellationToken, ValueTask<IReadOnlyList<DictionaryValues>>> Dictionaries,
    Func<TeamSpaceId, CancellationToken, ValueTask<IReadOnlyList<PathPatternDecided>>> Decisions)
{
    /// <summary>The reads of these sources and of the path decision journal.</summary>
    internal static PathReads Of(IPathPatternSources sources, IPathDecisionJournalGateway journal) =>
        new(sources.ContractsAsync, sources.ReadAsync, sources.PathsAsync, sources.DictionariesAsync, journal.DecisionsAsync);

    /// <summary>The reads of these sources, the decisions read through the function given.</summary>
    internal static PathReads Of(
        IPathPatternSources sources, Func<TeamSpaceId, CancellationToken, ValueTask<IReadOnlyList<PathPatternDecided>>> decisions) =>
        new(sources.ContractsAsync, sources.ReadAsync, sources.PathsAsync, sources.DictionariesAsync, decisions);

    /// <summary>The reads of the coverage sources, whose decisions are the journal's.</summary>
    internal static PathReads Of(IContractCoverageSources sources) =>
        new(sources.ContractsAsync, sources.ReadAsync, sources.PathsAsync, sources.DictionariesAsync, sources.DecisionsAsync);

    /// <summary>The listing of the team space: its journal first, then its contracts, its paths and its dictionaries.</summary>
    internal async ValueTask<PathPatternListViewModel> ListedAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var decided = await Decisions(teamSpaceId, cancellationToken);
        var read = await TeamRestContracts.OfAsync(await Contracts(teamSpaceId, cancellationToken), Read, cancellationToken);
        var paths = await Paths(teamSpaceId, cancellationToken);
        return PathPatternCatalogs.Listed(read, paths, await PathPatternCatalogs.DictionariesAsync(Dictionaries, teamSpaceId, cancellationToken), decided);
    }

    /// <summary>The pattern each path of the team space takes: its paths, its contracts, its dictionaries, then its decisions.</summary>
    internal async ValueTask<Func<ObservedPath, DecidedPattern>> DecidedAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        var paths = await Paths(teamSpaceId, cancellationToken);
        var read = await TeamRestContracts.OfAsync(await Contracts(teamSpaceId, cancellationToken), Read, cancellationToken);
        var named = await PathPatternCatalogs.DictionariesAsync(Dictionaries, teamSpaceId, cancellationToken);
        return PathPatternCatalogs.Decided(read, paths, named, await Decisions(teamSpaceId, cancellationToken));
    }
}
