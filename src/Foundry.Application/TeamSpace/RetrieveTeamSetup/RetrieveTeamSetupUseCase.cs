using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Retrieves the first launch of the caller's team space (E5.6): reads only the caller's team folder (§11 Isolation), for a member of
/// the team space, and says whether they may run it again (« Team context: Manage », A2.2).
/// </summary>
public sealed class RetrieveTeamSetupUseCase(ITeamSetupsGateway setups, IUserAuthorization user)
{
    public async Task<SetupOverviewViewModel> RetrieveAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(teamSpaceId);
        return SetupOverviewViewModel.Of(teamSpaceId, await setups.StateAsync(teamSpaceId, cancellationToken), await setups.SetupAsync(teamSpaceId, cancellationToken),
            user.ManagesContextOf(teamSpaceId));
    }
}
