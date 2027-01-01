using Foundry.Application.Catalogue.Published;
using Foundry.Application.Design;
using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The contracts the traffic of a team space is matched with, for the person who asks: an API private to teams of which they are none is
/// not among them, since whatever the traffic told of it would tell that it exists (A5.3, NFR-A02). The team space counts as one of their
/// teams: a pass that runs with no person still reads the private APIs of the team space it runs for.
/// </summary>
internal sealed class TeamContractsKeepingPrivateApis(ITeamContractSources contracts, ITeamSpaceApis catalogue, IUserAuthorization user) : ITeamContractSources
{
    public async ValueTask<TeamContracts> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        IReadOnlyList<TeamSpaceId> teams = [teamSpaceId, .. user.TeamSpaces()];
        return (await contracts.OfAsync(teamSpaceId, cancellationToken)).SeenBy(teams, await catalogue.PrivateToOthersAsync(teams, cancellationToken));
    }
}
