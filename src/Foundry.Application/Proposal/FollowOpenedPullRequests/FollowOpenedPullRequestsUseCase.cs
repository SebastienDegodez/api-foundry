using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="FollowOpenedPullRequestsCommand"/> (FR-104): for each team space holding a delivered examples
/// journal, each pull request still opened there is asked of its forge (<see cref="IPullRequestMergesGateway.StatusOfAsync"/>);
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

    public async Task HandleAsync(FollowOpenedPullRequestsCommand command, CancellationToken cancellationToken)
    {
        foreach (var teamSpace in await deliveries.TeamSpacesAsync(cancellationToken))
        {
            foreach (var pullRequest in (await deliveries.JournalAsync(teamSpace, cancellationToken)).OpenPullRequests())
            {
                await FollowAsync(teamSpace, pullRequest, cancellationToken);
            }
        }
    }

    private async Task FollowAsync(TeamSpaceId teamSpace, PullRequestLocation pullRequest, CancellationToken cancellationToken)
    {
        try
        {
            if (Settled((await forge.StatusOfAsync(pullRequest, cancellationToken)).Readiness) is { } state)
            {
                // The settlement is the one write of the round for that pull request: the stop token is checked before it,
                // then the write finishes under a budget so that a shutdown cannot cut it half done.
                using WriteBudget budget = WriteBudget.After(cancellationToken);
                await deliveries.SettleAsync(teamSpace, new PullRequestSettled(new PullRequestAddress(pullRequest.Address().OriginalString),
                    new PullRequestSettlement(state, clock.Now())), budget.Token);
            }
        }
        // Stryker disable once Logical : the pass-through of a host stop or a fatal failure, which no test provokes
        catch (Exception failed) when (failed is not (OutOfMemoryException or AccessViolationException) && !(failed is OperationCanceledException && cancellationToken.IsCancellationRequested))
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
