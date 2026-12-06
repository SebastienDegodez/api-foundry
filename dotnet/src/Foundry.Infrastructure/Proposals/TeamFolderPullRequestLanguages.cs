using Foundry.Application.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposals;

/// <summary>The language each team space writes its pull requests in: the one its team folder configures (E1.20).</summary>
public sealed class TeamFolderPullRequestLanguages(ITeamFolderGateway teamFolder) : IPullRequestLanguagesGateway
{
    public Language Of(TeamSpaceId teamSpaceId) =>
        Language.PreferredAmong([teamFolder.Configuration(teamSpaceId).PullRequestLanguage.Code]);
}
