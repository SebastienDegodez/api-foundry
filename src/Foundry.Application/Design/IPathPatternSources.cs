using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: what the path patterns of a team space are named from (E2.8, E2.12), read as data: the contracts it reads, the
/// paths its exchanges observed and its dictionaries. Synchronous while its callers are: an adapter never blocks on a Task.
/// <see cref="PathPatternCatalog"/> decides from what is read; the adapter owns no rule. The dictionaries throw
/// <c>DictionaryNotReadableException</c> when one cannot be read: the callers tolerate it.
/// </summary>
public interface IPathPatternSources
{
    /// <summary>The contracts of the team space read as REST contracts, and the sources that did not answer.</summary>
    TeamRestContracts.Read Contracts(TeamSpaceId teamSpaceId);

    /// <summary>The paths the team space's exchanges observed, one per call, in arrival order.</summary>
    IReadOnlyList<ObservedPath> Paths(TeamSpaceId teamSpaceId);

    /// <summary>The dictionaries of the team space, whether or not it set a seed.</summary>
    IReadOnlyList<DictionaryValues> Dictionaries(TeamSpaceId teamSpaceId);
}
