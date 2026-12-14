using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The path patterns of a team space as the use cases read them (E2.8, E2.12): the reads of <see cref="IPathPatternSources"/>
/// and of the journal, in the order each answer needs them, then the <see cref="PathPatternCatalog"/> built from them. A
/// dictionary that cannot be read counts as none. Reads only; holds no port.
/// </summary>
internal static class PathPatternCatalogs
{
    /// <summary>The listing of the team space: its journal first, then its contracts, its paths and its dictionaries.</summary>
    internal static PathPatternListViewModel Listed(
        IPathPatternSources sources, IPathDecisionJournalGateway journal, TeamSpaceId teamSpaceId)
    {
        var decided = journal.Decisions(teamSpaceId);
        var read = TeamRestContracts.Of(sources.Contracts(teamSpaceId), sources.Read);
        var templates = ContractPathTemplates.Of(read.RestContracts());
        var catalog = new PathPatternCatalog(templates, sources.Paths(teamSpaceId), Dictionaries(sources, teamSpaceId), decided);
        return PathPatternListViewModel.Of(catalog, read.Unreached, decided);
    }

    /// <summary>The pattern each path of the team space takes: its paths, its contracts, its dictionaries, then its journal.</summary>
    internal static Func<ObservedPath, DecidedPattern> Decided(
        IPathPatternSources sources, IPathDecisionJournalGateway journal, TeamSpaceId teamSpaceId) =>
        Decided(sources, journal.Decisions, teamSpaceId);

    /// <summary>The same pattern, the journal read through the decisions it answers (the team space's decisions, in order).</summary>
    internal static Func<ObservedPath, DecidedPattern> Decided(
        IPathPatternSources sources, Func<TeamSpaceId, IReadOnlyList<PathPatternDecided>> decisions, TeamSpaceId teamSpaceId)
    {
        var paths = sources.Paths(teamSpaceId);
        var read = TeamRestContracts.Of(sources.Contracts(teamSpaceId), sources.Read);
        var templates = ContractPathTemplates.Of(read.RestContracts());
        var dictionaries = Dictionaries(sources, teamSpaceId);
        var decided = decisions(teamSpaceId);
        return new PathPatternCatalog(templates, paths, dictionaries, decided).Decided();
    }

    private static IReadOnlyList<NamingDictionaryFile> Dictionaries(IPathPatternSources sources, TeamSpaceId teamSpaceId)
    {
        try
        {
            return [.. sources.Dictionaries(teamSpaceId).Select(dictionary =>
                new NamingDictionaryFile(dictionary.Name, new DictionaryEntries(dictionary.Field, dictionary.Values)))];
        }
        catch (Foundry.Domain.TeamContext.DictionaryNotReadableException)
        {
            return [];
        }
    }
}
