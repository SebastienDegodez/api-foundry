using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.Design;

/// <summary>
/// Port: the contracts of a team space from its declared repository and from Microcks, under the API ownership rule (§11
/// Isolation). Synchronous while its callers are: the adapter reads Microcks, the forge and the team folder in the same thread.
/// </summary>
public interface ITeamContractSources
{
    /// <summary>The contracts of the team space, and the sources that did not answer, with the repository it declared.</summary>
    TeamContracts Of(TeamSpaceId teamSpaceId);
}
