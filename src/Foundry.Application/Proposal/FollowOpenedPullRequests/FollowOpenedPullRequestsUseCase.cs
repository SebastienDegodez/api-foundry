using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="FollowOpenedPullRequestsCommand"/> (FR-104): for each team space holding a delivered examples
/// journal, each pull request still opened there is asked of its forge (<see cref="IPullRequestMergesGateway.StatusOf"/>);
/// one merged or closed without a merge is kept settled, once, at the time of the clock; any other answer leaves it opened
/// for the next round. A pull request whose forge fails is logged and asked again at the next round, the others are
/// followed all the same.
/// </summary>
public sealed class FollowOpenedPullRequestsUseCase(
    IDeliveredExamplesJournalGateway deliveries,
    IPullRequestMergesGateway forge,
    IDecisionClock clock,
    IPullRequestFollowUpLog? log = null)
{
    private readonly IPullRequestFollowUpLog log = log ?? new NoPullRequestFollowUpLog();

    public void Handle(FollowOpenedPullRequestsCommand command)
    {
        foreach (var teamSpace in deliveries.TeamSpaces())
        {
            foreach (var pullRequest in deliveries.Journal(teamSpace).OpenPullRequests())
            {
                Follow(teamSpace, pullRequest);
            }
        }
    }

    private void Follow(TeamSpaceId teamSpace, PullRequestLocation pullRequest)
    {
        try
        {
            if (Settled(forge.StatusOf(pullRequest).Readiness) is { } state)
            {
                deliveries.Settle(teamSpace, new PullRequestSettled(new PullRequestAddress(pullRequest.Address().OriginalString),
                    new PullRequestSettlement(state, clock.Now())));
            }
        }
        catch (Exception failed) when (failed is not (OutOfMemoryException or AccessViolationException))
        {
            log.NotFollowed(teamSpace.Value, Printable.Of(pullRequest.Address().OriginalString), Printable.Of(failed.Message));
        }
    }

    private static PullRequestState? Settled(MergeReadiness readiness) => readiness switch
    {
        MergeReadiness.Merged => PullRequestState.Merged,
        MergeReadiness.Closed => PullRequestState.Closed,
        _ => null,
    };
}
