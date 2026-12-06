using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Gateway to the forge a pull request Foundry opened lives on (E4.3, E1.5): « What do you say of the pull request of
/// this number? Merge it, expecting the head commit Foundry pushed. » A merge is asked as any member would ask it: never
/// past a required check, a required review or a branch rule. Evolution rule: additions only. Port of the Java
/// <c>PullRequestMerges</c>.
/// </summary>
public interface IPullRequestMergesGateway
{
    /// <summary>
    /// The status the forge reports now of the pull request of that number, with its number and head as the forge names
    /// them; <see cref="MergeReadiness.Merged"/> once the forge merged it, <see cref="MergeReadiness.Closed"/> when it was
    /// closed without a merge.
    /// </summary>
    ForgePullRequestStatus StatusOf(PullRequestLocation pullRequest);

    /// <summary>
    /// Merges the pull request of that number, only while its head is still the commit Foundry pushed: any other head
    /// makes it <see cref="ForgeMergeOutcome.Moved"/>. A forge that completes the merge later answers
    /// <see cref="ForgeMergeOutcome.Pending"/>.
    /// </summary>
    ForgeMergeResult Merge(PullRequestLocation pullRequest);
}
