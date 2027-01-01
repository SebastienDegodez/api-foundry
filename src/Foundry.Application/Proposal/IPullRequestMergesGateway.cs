using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Gateway to the forge a pull request Foundry opened lives on (E4.3, E1.5): « What do you say of the pull request of
/// this number? Merge it, expecting the head commit Foundry pushed. » A merge is asked as any member would ask it: never
/// past a required check, a required review or a branch rule. Evolution rule: additions only.
/// </summary>
public interface IPullRequestMergesGateway
{
    /// <summary>What the forge says of that pull request: its status, read without blocking.</summary>
    ValueTask<ForgePullRequestStatus> StatusOfAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken);

    /// <summary>Asks the forge to merge that pull request, expecting the head commit Foundry pushed, without blocking.</summary>
    ValueTask<ForgeMergeResult> MergeAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken);

    /// <summary>
    /// Closes that pull request without merging it, and deletes its branch while it still holds only the commit Foundry pushed. Whether it
    /// is closed then, now or before: not when it was merged.
    /// </summary>
    ValueTask<bool> CloseAsync(PullRequestLocation pullRequest, CancellationToken cancellationToken);
}
