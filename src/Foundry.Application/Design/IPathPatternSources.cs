using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: what the path patterns of a team space are named from (E2.8, E2.12), read as data: the contracts it reads, the
/// paths its exchanges observed and its dictionaries. Synchronous while its callers are: an adapter never blocks on a Task.
/// The adapter forwards each read and owns no rule: <see cref="TeamRestContracts"/> and <see cref="PathPatternCatalog"/>
/// decide from what is read. The dictionaries throw <c>DictionaryNotReadableException</c> when one cannot be read: the
/// callers tolerate it.
/// </summary>
public interface IPathPatternSources
{
    /// <summary>The contracts of the team space as its sources read them, and the sources that did not answer.</summary>
    TeamContracts Contracts(TeamSpaceId teamSpaceId);

    /// <summary>Reads one contract document as a REST contract; throws when it cannot be read.</summary>
    RestContract Read(ContractDocument document);

    /// <summary>The paths the team space's exchanges observed, one per call, in arrival order.</summary>
    IReadOnlyList<ObservedPath> Paths(TeamSpaceId teamSpaceId);

    /// <summary>The dictionaries of the team space, whether or not it set a seed.</summary>
    IReadOnlyList<DictionaryValues> Dictionaries(TeamSpaceId teamSpaceId);

    /// <summary>Async twin of <see cref="Contracts"/>.</summary>
    ValueTask<TeamContracts> ContractsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="Read"/>.</summary>
    ValueTask<RestContract> ReadAsync(ContractDocument document, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="Paths"/>.</summary>
    ValueTask<IReadOnlyList<ObservedPath>> PathsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="Dictionaries"/>.</summary>
    ValueTask<IReadOnlyList<DictionaryValues>> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
