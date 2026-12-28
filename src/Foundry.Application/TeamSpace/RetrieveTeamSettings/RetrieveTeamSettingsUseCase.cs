using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>Retrieves the settings of a team space from its own folder only (§11 Isolation); writes nothing. Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).</summary>
public sealed class RetrieveTeamSettingsUseCase(ITeamFolderGateway teamFolder, IUserAuthorization user)
{
    public async Task<TeamSettingsViewModel> RetrieveAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(teamSpaceId);
        var configuration = await teamFolder.ConfigurationAsync(teamSpaceId, cancellationToken);
        return new TeamSettingsViewModel(teamSpaceId.Value, configuration.Seed?.Value, configuration.PullRequestLanguage.Code, configuration.Examples.Text);
    }
}
