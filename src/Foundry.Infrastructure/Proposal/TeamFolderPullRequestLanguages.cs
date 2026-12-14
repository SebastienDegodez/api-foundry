using Foundry.Application.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The pull request language of each team space: the <c>prLanguage</c> key of its <c>.foundry/config.yaml</c>, read through
/// <see cref="ITeamFolderGateway"/>, English when it names none (E1.21, §11 Langues). It translates Team context's
/// <c>PullRequestLanguage</c> into the shared kernel's <see cref="Language"/>, so Proposal never sees a type of Team context.
/// </summary>
public sealed class TeamFolderPullRequestLanguages(ITeamFolderGateway teamFolder) : IPullRequestLanguagesGateway
{
    public Language Of(TeamSpaceId teamSpaceId) =>
        Language.PreferredAmong([teamFolder.Configuration(teamSpaceId).PullRequestLanguage.Code]);

    public async ValueTask<Language> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        Language.PreferredAmong([(await teamFolder.ConfigurationAsync(teamSpaceId, cancellationToken).ConfigureAwait(false)).PullRequestLanguage.Code]);
}
