using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The settings of the Settings screen a person changed (PRD §19, §10): the pull request language and the retention of the
/// team space's traffic, as typed, each none when left as it was.
/// </summary>
public sealed record SpaceSettingsEdit(string? Language, string? RetentionDays) : TeamFolderEdit
{
    /// <summary>
    /// « Team context: Manage », of who administers the space: the settings decide for everyone who works in it. Refused with
    /// <see cref="ContextManagementMissingException"/> to its other members who may change it.
    /// </summary>
    public override void RequireRightOf(IUserAuthorization user, TeamSpaceId teamSpaceId) => user.RequireContextManagement(teamSpaceId);

    public override PullRequestKind Kind => PullRequestKind.TeamSettings;

    public override ValueTask<TeamFolderRevision> RevisedByAsync(
        ITeamFolderRevisionSources sources, TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        TeamFolderRevisions.SpaceSettingsAsync(ConfigurationReads.Of(sources), teamSpaceId, Language, RetentionDays, cancellationToken);
}
