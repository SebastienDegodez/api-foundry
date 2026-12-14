using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Port: the contracts of a team space from its declared repository and from Microcks, under the API ownership rule (§11
/// Isolation). The synchronous reads stay for the callers that are still synchronous (the other contexts' use cases); the async twin serves the async use cases.
/// </summary>
public interface ITeamContractSources
{
    /// <summary>The contracts of the team space, and the sources that did not answer, with the repository it declared.</summary>
    TeamContracts Of(TeamSpaceId teamSpaceId);

    /// <summary>The contract of the team's declared repository at that path, on the main branch; none when it is not read or does not answer.</summary>
    RepositoryContract? At(TeamSpaceId teamSpaceId, string path);

    /// <summary>Async twin of <see cref="At"/>: the same contract, read without blocking.</summary>
    ValueTask<RepositoryContract?> AtAsync(TeamSpaceId teamSpaceId, string path, CancellationToken cancellationToken);

    /// <summary>Async twin of <see cref="Of"/>: the same contracts, read without blocking.</summary>
    ValueTask<TeamContracts> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
