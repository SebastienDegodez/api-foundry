using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// A dictionary of the team folder and its whole edited text (E5.3), written by a person: the team's own test data, where
/// a credential is only flagged (E1.10, PO decision: the team handles it, Foundry signals it).
/// </summary>
public sealed record DictionaryEdit(string Dictionary, string Text) : TeamFolderEdit
{
    public override TeamFolderRevision RevisedBy(ITeamFolderRevisionSources sources, TeamSpaceId teamSpaceId) =>
        TeamFolderRevisions.Dictionary(sources, teamSpaceId, Dictionary, Text);

    public override ValueTask<TeamFolderRevision> RevisedByAsync(
        ITeamFolderRevisionSources sources, TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        TeamFolderRevisions.DictionaryAsync(DictionaryReads.Of(sources), teamSpaceId, Dictionary, Text, cancellationToken);

    public override CheckResult SecretCheck(RevisedFile file, PullRequestText description) =>
        file.SecretCheckOfTestData(description);
}
