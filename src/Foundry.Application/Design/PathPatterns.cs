using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.Shared.Traffic;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The path patterns of a team space (E2.8, E2.12): the paths of the exchanges it keeps (<c>ListObservedExchanges</c>,
/// Traffic observation) named by <c>path.naming v2</c> after its contracts (<c>ListTeamContracts</c>) and its dictionaries
/// (<c>RetrieveTeamDictionaries</c>, Team context; none when one cannot be read), then the decisions of its journal
/// applied; the first <see cref="Shown"/> patterns listed, the others counted. Reads only.
/// </summary>
public sealed class PathPatterns
{
    /// <summary>The patterns listed at most; the others are counted, not listed.</summary>
    public const int Shown = 500;

    private const int ObservedShown = 3;

    private readonly ITeamContractSources teamContracts;
    private readonly IContractReaderGateway contractReader;
    private readonly Sources sources;

    public PathPatterns(
        ITeamContractSources teamContracts,
        IContractReaderGateway contractReader,
        IObservedExchanges observedExchanges,
        ITeamDictionaries dictionaries,
        IPathDecisionJournalGateway journal)
    {
        this.teamContracts = teamContracts;
        this.contractReader = contractReader;
        sources = new Sources(observedExchanges, dictionaries, journal);
    }

    /// <summary>The patterns, in the order the first call of each arrived, and the journal, most recent first.</summary>
    public PathPatternListViewModel Of(TeamSpaceId teamSpaceId)
    {
        var decided = sources.Journal.Decisions(teamSpaceId);
        var read = Contracts(teamSpaceId);
        var groups = Paths(teamSpaceId).Grouped(Naming(teamSpaceId, read), Decisions(decided));
        return new PathPatternListViewModel(
            PathNamingV2.Reference,
            [.. groups.Take(Shown).Select(group => new ObservedPathPattern(
                group.Decided.Pattern, group.Decided.Status, group.Calls(), [.. group.Observed(ObservedShown)]))],
            Math.Max(0, groups.Count - Shown),
            read.Unreached,
            [.. decided.Reverse()]);
    }

    /// <summary>
    /// The pattern each path of the team space takes, as the Sources screen shows it: named by <c>path.naming v2</c>, then
    /// the decisions of its journal applied; each distinct path decided once.
    /// </summary>
    public Func<ObservedPath, DecidedPattern> Decided(TeamSpaceId teamSpaceId) =>
        Paths(teamSpaceId).Decided(Naming(teamSpaceId, Contracts(teamSpaceId)), Decisions(sources.Journal.Decisions(teamSpaceId)));

    private static PathDecisions Decisions(IEnumerable<PathPatternDecided> decided) => new(decided.Select(one => one.Decision));

    private TeamRestContracts.Read Contracts(TeamSpaceId teamSpaceId) =>
        TeamRestContracts.Of(teamContracts.Of(teamSpaceId), contractReader.Read);

    private PathNamingV2 Naming(TeamSpaceId teamSpaceId, TeamRestContracts.Read read) =>
        new(ContractPathTemplates.Of(read.RestContracts()), Dictionaries(teamSpaceId));

    private ObservedPaths Paths(TeamSpaceId teamSpaceId) =>
        new(sources.ObservedExchanges.List(teamSpaceId).Select(exchange => new ObservedPath(exchange.Path)));

    private NamingDictionaries Dictionaries(TeamSpaceId teamSpaceId)
    {
        try
        {
            return new NamingDictionaries(sources.Dictionaries.Of(teamSpaceId)
                .Select(dictionary => new NamingDictionaryFile(dictionary.Name, new DictionaryEntries(dictionary.Field, dictionary.Values))));
        }
        catch (Foundry.Domain.TeamContext.DictionaryNotReadableException)
        {
            return new NamingDictionaries([]);
        }
    }

    /// <summary>What the patterns read besides the contracts: the exchanges, the dictionaries and the journal.</summary>
    private sealed record Sources(
        IObservedExchanges ObservedExchanges, ITeamDictionaries Dictionaries, IPathDecisionJournalGateway Journal);
}
