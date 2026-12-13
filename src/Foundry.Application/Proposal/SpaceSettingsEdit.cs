using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// The settings of the Settings screen a person changed (PRD §19, §10): the pull request language and the retention of the
/// team space's traffic, as typed, each none when left as it was.
/// </summary>
public sealed record SpaceSettingsEdit(string? Language, string? RetentionDays) : TeamFolderEdit
{
    public override TeamFolderRevision RevisedBy(ITeamFolderRevisionSources sources, TeamSpaceId teamSpaceId) =>
        TeamFolderRevisions.SpaceSettings(sources, teamSpaceId, Language, RetentionDays);
}
