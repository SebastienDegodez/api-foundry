using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>
/// Port: the team that owns an API among the teams of a person, as the catalogue tells it (EP-007 AC-05): only a member of it
/// initialises the SDK repository of the API. None for an API the catalogue does not hold, one without owner, an unknown owner, or no
/// team of the person among its teams.
/// </summary>
public interface ISdkApiOwners
{
    Task<TeamSpaceId?> OwnerTeamOfAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken);
}
