using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// An edit of a team space's folder a person wants to open as a pull request (E5.3): a dictionary, the confidence
/// threshold, or a learned value promoted into the memory (E4.2), or a value observed in traffic added to its dictionary
/// (E4.7). Team context revises it. An abstract record: one case per edit.
/// </summary>
public abstract record TeamFolderEdit
{
    private protected TeamFolderEdit()
    {
    }

    /// <summary>
    /// Refuses who may not make this edit in the team space (A2.2): a contributor changes the team context; an edit that asks for more
    /// says so.
    /// </summary>
    public virtual void RequireRightOf(IUserAuthorization user, TeamSpaceId teamSpaceId) => user.RequireChange(teamSpaceId);

    /// <summary>What the pull request of this edit is asked for.</summary>
    public virtual PullRequestKind Kind => PullRequestKind.TeamFolder;

    /// <summary>The revision of the team space's folder this edit makes, its reads awaited.</summary>
    public abstract ValueTask<TeamFolderRevision> RevisedByAsync(
        ITeamFolderRevisionSources sources, TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>
    /// The no-secret check of E1.10 on the revised file and the pull request text: strict, any secret refused with
    /// <c>DeliveryBlocked</c>, for what a person did not write in the team folder themselves (a learned value, a value
    /// observed in traffic, the configuration).
    /// </summary>
    public virtual CheckResult SecretCheck(RevisedFile file, PullRequestText description) => file.SecretCheck(description);
}
