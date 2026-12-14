using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// A value observed in traffic a person promotes into the dictionary it is proposed to, by a pull request (E4.7): that
/// dictionary and the value.
/// </summary>
public sealed record DictionaryAddition(string? Dictionary, string? Value) : TeamFolderEdit
{
    public override TeamFolderRevision RevisedBy(ITeamFolderRevisionSources sources, TeamSpaceId teamSpaceId) =>
        TeamFolderRevisions.DictionaryValue(sources, teamSpaceId, Dictionary, Value);

    public override ValueTask<TeamFolderRevision> RevisedByAsync(
        ITeamFolderRevisionSources sources, TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        TeamFolderRevisions.DictionaryValueAsync(DictionaryReads.Of(sources), teamSpaceId, Dictionary, Value, cancellationToken);
}
