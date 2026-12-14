using Foundry.Application.Shared.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: what the contract coverage of a team space is measured from (E2.18, E2.10), read as data: the field divergence
/// sources it extends (its contracts, its flows, its exchanges, its path decisions, the Microcks imports), the paths its
/// exchanges observed and its dictionaries (the path patterns, <see cref="IPathPatternSources"/>), its observation window
/// and the query parameters each contract declares as API keys. Synchronous while its callers are: an adapter never blocks
/// on a Task. The adapter forwards each read and owns no rule: <see cref="ContractCoverage"/> decides from what is read.
/// <see cref="ImportedApis"/> may throw <c>MicrocksUnavailableException</c> while Microcks does not answer: the coverage
/// tolerates it. The dictionaries throw <c>DictionaryNotReadableException</c> when one cannot be read: the callers tolerate it.
/// </summary>
public interface IContractCoverageSources : ITrafficDesignSources
{
    /// <summary>The paths the team space's exchanges observed, one per call, in arrival order.</summary>
    IReadOnlyList<ObservedPath> Paths(TeamSpaceId teamSpaceId);

    /// <summary>The dictionaries of the team space, whether or not it set a seed.</summary>
    IReadOnlyList<DictionaryValues> Dictionaries(TeamSpaceId teamSpaceId);

    /// <summary>The window the traffic of the team space covers.</summary>
    ObservationWindow Window(TeamSpaceId teamSpaceId);

    /// <summary>Async twin of <see cref="Paths"/>.</summary>
    ValueTask<IReadOnlyList<ObservedPath>> PathsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="Dictionaries"/>.</summary>
    ValueTask<IReadOnlyList<DictionaryValues>> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="Window"/>.</summary>
    ValueTask<ObservationWindow> WindowAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The query parameters the contract declares as API keys; they carry a credential.</summary>
    IReadOnlyList<string> QueryKeysOf(ContractDocument document);
}
