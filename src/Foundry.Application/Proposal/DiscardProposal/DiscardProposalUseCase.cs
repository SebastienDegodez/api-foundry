using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="DiscardProposalCommand"/>: the journal tells who takes the proposal back (§11 Audit), then it leaves its team
/// space, once whoever asks at the same time (<see cref="ProposalLocks"/>). Refused to who may not change its API
/// (<see cref="ChangeableProposals"/>), and once a pull request was opened from it (<see cref="ProposalDeliveredException"/>), which is
/// then what is to be taken back; approved without any example that leaves, the journal cannot tell whether one was
/// (<see cref="ProposalAlreadyApprovedException"/>). One the journal tells already taken back is left as it is.
/// </summary>
public sealed class DiscardProposalUseCase(IProposalAccess proposals, IDecisionJournalGateway journal, IDecisionClock clock, ProposalLocks locks)
{
    public async Task HandleAsync(DiscardProposalCommand command, CancellationToken cancellationToken)
    {
        // Found first, so that a request for no proposal takes no lock: a lock between replicas may leave a file.
        if (await proposals.FindToChangeAsync(command.ProposalId, command.TeamSpaceId, cancellationToken) is null)
        {
            await RequireDiscardedAsync(command, cancellationToken);
            return;
        }

        await locks.RunAsync(command.ProposalId, command.TeamSpaceId, () => DiscardAsync(command, cancellationToken), cancellationToken);
    }

    private async Task RequireDiscardedAsync(DiscardProposalCommand command, CancellationToken cancellationToken)
    {
        if (!(await journal.DecisionsAsync(command.TeamSpaceId, cancellationToken)).Any(decided => decided.Discards(command.ProposalId)))
        {
            throw new ProposalNotFoundException(command.ProposalId);
        }
    }

    private async Task DiscardAsync(DiscardProposalCommand command, CancellationToken cancellationToken)
    {
        if (await proposals.FindToChangeAsync(command.ProposalId, command.TeamSpaceId, cancellationToken) is not { } proposal)
        {
            return;
        }

        if (proposal.LeftUntold())
        {
            throw new ProposalAlreadyApprovedException();
        }

        if ((await journal.DecisionsAsync(command.TeamSpaceId, cancellationToken)).FirstOrDefault(decided => decided.OpensThePullRequestOf(command.ProposalId)) is { } opening)
        {
            throw new ProposalDeliveredException(opening.Ruling.Verdict.Reason.Text);
        }

        // Told before it is done, and whole: a stop between the two would leave a proposal told taken back and still reviewed.
        using var budget = WriteBudget.After(cancellationToken);
        foreach (var decided in proposal.Discarded(new DecisionStamp(command.Reviewer, clock.Now())))
        {
            await journal.RecordAsync(command.TeamSpaceId, decided, budget.Token);
        }

        await proposals.Proposals().RemoveAsync(command.ProposalId, command.TeamSpaceId, budget.Token);
    }
}
