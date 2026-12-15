using Foundry.Application.Design.Published;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Traffic.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: what the contract coverage of a team space is measured from (E2.18, E2.10), read as data: the traffic design
/// sources it extends (its contracts, its flows, its exchanges, its path decisions, the Microcks imports), the paths its
/// exchanges observed and its dictionaries (the path patterns, <see cref="IPathPatternSources"/>), its observation window
/// and the query parameters each contract declares as API keys. The adapter forwards each read and owns no rule: <see cref="ContractCoverage"/> decides from what is read.
/// <see cref="ITrafficDesignSources.ImportedApisAsync"/> may throw <c>MicrocksUnavailableException</c> while Microcks does not answer: the coverage
/// tolerates it. The dictionaries throw <c>DictionaryNotReadableException</c> when one cannot be read: the callers tolerate it.
/// </summary>
public interface IContractCoverageSources : ITrafficDesignSources
{
    ValueTask<IReadOnlyList<ObservedPath>> PathsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    ValueTask<IReadOnlyList<DictionaryValues>> DictionariesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    ValueTask<ObservationWindow> WindowAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The query parameters the contract declares as API keys; they carry a credential.</summary>
    IReadOnlyList<string> QueryKeysOf(ContractDocument document);
}
