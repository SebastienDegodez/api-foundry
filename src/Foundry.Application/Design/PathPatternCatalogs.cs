using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic.Published;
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
    /// <summary>The listing of what was read already: the contracts, the paths, the dictionaries and the decisions.</summary>
    internal static PathPatternListViewModel Listed(
        TeamRestContracts.Read read,
        IReadOnlyList<ObservedPath> paths,
        IReadOnlyList<NamingDictionaryFile> dictionaries,
        IReadOnlyList<PathPatternDecided> decided)
    {
        var templates = ContractPathTemplates.Of(read.RestContracts());
        return PathPatternListViewModel.Of(new PathPatternCatalog(templates, paths, dictionaries, decided), read.Unreached, decided);
    }

    /// <summary>The pattern each path takes, from what was read already.</summary>
    internal static Func<ObservedPath, DecidedPattern> Decided(
        TeamRestContracts.Read read,
        IReadOnlyList<ObservedPath> paths,
        IReadOnlyList<NamingDictionaryFile> dictionaries,
        IReadOnlyList<PathPatternDecided> decided) =>
        new PathPatternCatalog(ContractPathTemplates.Of(read.RestContracts()), paths, dictionaries, decided).Decided();

    /// <summary>The dictionaries of the team space, read: one that cannot be read counts as none.</summary>
    internal static async ValueTask<IReadOnlyList<NamingDictionaryFile>> DictionariesAsync(
        Func<TeamSpaceId, CancellationToken, ValueTask<IReadOnlyList<DictionaryValues>>> dictionaries,
        TeamSpaceId teamSpaceId,
        CancellationToken cancellationToken)
    {
        try
        {
            return Named(await dictionaries(teamSpaceId, cancellationToken));
        }
        catch (Foundry.Domain.TeamContext.DictionaryNotReadableException)
        {
            return [];
        }
    }

    private static IReadOnlyList<NamingDictionaryFile> Named(IReadOnlyList<DictionaryValues> dictionaries) =>
        [.. dictionaries.Select(dictionary => new NamingDictionaryFile(dictionary.Name, new DictionaryEntries(dictionary.Field, dictionary.Values)))];
}
