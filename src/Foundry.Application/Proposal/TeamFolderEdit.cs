using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// An edit of a team space's folder a person wants to open as a pull request (E5.3): a dictionary, the confidence
/// threshold, or a learned value promoted into the memory (E4.2), or a value observed in traffic added to its dictionary
/// (E4.7). Team context revises it. The Java sealed interface <c>TeamFolderEdit</c>, an abstract record here.
/// </summary>
public abstract record TeamFolderEdit
{
    private protected TeamFolderEdit()
    {
    }

    public abstract TeamFolderRevision RevisedBy(ReviseTeamFolder revise, TeamSpaceId teamSpaceId);

    /// <summary>
    /// The no-secret check of E1.10 on the revised file and the pull request text: strict, any secret refused with
    /// <c>DeliveryBlocked</c>, for what a person did not write in the team folder themselves (a learned value, a value
    /// observed in traffic, the configuration).
    /// </summary>
    public virtual CheckResult SecretCheck(RevisedFile file, PullRequestText description) => file.SecretCheck(description);
}
