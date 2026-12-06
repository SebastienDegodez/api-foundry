using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>Retrieves the settings of a team space from its own folder only (§11 Isolation); writes nothing.</summary>
public sealed class RetrieveTeamSettingsUseCase(ITeamFolderGateway teamFolder)
{
    public TeamSettingsViewModel Retrieve(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var configuration = teamFolder.Configuration(teamSpaceId);
        return new TeamSettingsViewModel(teamSpaceId.Value, configuration.Seed?.Value, configuration.PullRequestLanguage.Code, configuration.Examples.Text);
    }
}
