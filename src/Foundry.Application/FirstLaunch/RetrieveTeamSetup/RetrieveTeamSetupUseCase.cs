using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.FirstLaunch;

/// <summary>Retrieves the first launch of the caller's team space (E5.6): reads only the caller's team folder (§11 Isolation).</summary>
public sealed class RetrieveTeamSetupUseCase(ITeamSetupsGateway setups)
{
    public async Task<SetupOverviewViewModel> RetrieveAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        SetupOverviewViewModel.Of(teamSpaceId, await setups.StateAsync(teamSpaceId, cancellationToken), await setups.SetupAsync(teamSpaceId, cancellationToken));
}
