using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// A learned value a person promotes into <c>.foundry/memory/</c> by a pull request (E4.2): its field and its value, as the
/// team memory proposes them.
/// </summary>
public sealed record MemoryPromotion(string Field, string Value) : TeamFolderEdit
{
    public override TeamFolderRevision RevisedBy(ITeamFolderRevisionSources sources, TeamSpaceId teamSpaceId) =>
        TeamFolderRevisions.Memory(sources, teamSpaceId, Field, Value);

    public override ValueTask<TeamFolderRevision> RevisedByAsync(
        ITeamFolderRevisionSources sources, TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        TeamFolderRevisions.MemoryAsync(MemoryReads.Of(sources), teamSpaceId, Field, Value, cancellationToken);
}
