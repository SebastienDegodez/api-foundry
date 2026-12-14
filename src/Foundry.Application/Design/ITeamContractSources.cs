using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the contracts of a team space from its declared repository and from Microcks, under the API ownership rule (§11
/// Isolation).
/// </summary>
public interface ITeamContractSources
{
    /// <summary>The contract of the team's declared repository at that path, on the main branch; none when it is not read or does not answer.</summary>
    ValueTask<RepositoryContract?> AtAsync(TeamSpaceId teamSpaceId, string path, CancellationToken cancellationToken);

    /// <summary>The contracts of the team space, and the sources that did not answer, with the repository it declared.</summary>
    ValueTask<TeamContracts> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
