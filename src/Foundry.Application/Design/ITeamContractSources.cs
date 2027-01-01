using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the contracts of a team space from its declared repository and from Microcks, under the API ownership rule (§11
/// Isolation). For a person, without the APIs private to teams of which they are none (A5.3); whoever keeps those the team space owns alone
/// asks <see cref="IWholeTeamContractSources"/>.
/// </summary>
public interface ITeamContractSources
{
    /// <summary>The contracts of the team space, and the sources that did not answer, with the repository it declared.</summary>
    ValueTask<TeamContracts> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
