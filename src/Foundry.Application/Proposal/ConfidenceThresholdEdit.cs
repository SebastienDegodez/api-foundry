using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>The confidence threshold of the team, as the person typed it (E5.3).</summary>
public sealed record ConfidenceThresholdEdit(string Threshold) : TeamFolderEdit
{
    public override TeamFolderRevision RevisedBy(ITeamFolderRevisionSources sources, TeamSpaceId teamSpaceId) =>
        TeamFolderRevisions.ConfidenceThreshold(sources, teamSpaceId, Threshold);

    public override ValueTask<TeamFolderRevision> RevisedByAsync(
        ITeamFolderRevisionSources sources, TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        TeamFolderRevisions.ConfidenceThresholdAsync(ConfigurationReads.Of(sources), teamSpaceId, Threshold, cancellationToken);
}
