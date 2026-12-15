using Foundry.Application.Shared;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: where the follow-up of the opened pull requests says which one it could not follow, left to the next round.
/// The failure is already <see cref="Printable"/>.
/// </summary>
public interface IPullRequestFollowUpLog
{
    void NotFollowed(string teamSpaceId, string pullRequest, string failure);
}
