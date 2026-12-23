using Foundry.Application.Shared;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="CancelAutomaticAcceptanceCommand"/> (E4.3, PRD §11 Audit): the proposal appends the cancellation to
/// the team space's journal with the person who cancelled, then cancels the automatic acceptance of the item, under its
/// lock, the one the automatic merge of the same proposal takes too, so neither interleaves with the other. When the
/// proposal was already approved, the withdrawal proposal is committed first, under the identifier of the command, so a
/// retry after a failure replaces it; then the entry is journaled and the proposal committed, each under a write budget
/// of its own. An item already withdrawn is refused with <see cref="AutomaticAcceptanceNotFoundException"/>, so one
/// acceptance is never withdrawn twice. Nothing is written to any repository: a person delivers the withdrawal. The entry point reads the withdrawal
/// back with <see cref="RetrieveWithdrawalUseCase"/>.
/// </summary>
public sealed class CancelAutomaticAcceptanceUseCase
{
    private readonly IProposalRepository proposals;
    private readonly IUnitOfWork unitOfWork;
    private readonly IDecisionJournals journal;
    private readonly IRejectionFilter filter;
    private readonly ProposalLocks locks;

    /// <summary>
    /// A cancellation that waits for the automatic merge of the same proposal, which shares these locks, and that merge
    /// for it (E4.3).
    /// </summary>
    public CancelAutomaticAcceptanceUseCase(IProposalRepository proposals, IUnitOfWork unitOfWork,
        IDecisionJournals journal, IRejectionFilter filter, ProposalLocks locks)
    {
        this.locks = locks;
        this.proposals = proposals;
        this.unitOfWork = unitOfWork;
        this.journal = journal;
        this.filter = filter;
    }

    /// <summary>Cancels the automatic acceptance; commits the withdrawal proposal under the given identifier, when the proposal was already approved.</summary>
    public async Task HandleAsync(CancelAutomaticAcceptanceCommand command, CancellationToken cancellationToken)
    {
        // Found first, so that a request for no proposal takes no lock: a lock between replicas may leave a file.
        _ = await FoundAsync(command, cancellationToken);
        await locks.RunAsync(command.ProposalId, command.TeamSpaceId, () => CancelAsync(command, cancellationToken), cancellationToken);
    }

    private async Task<Domain.Proposal.Proposal> FoundAsync(CancelAutomaticAcceptanceCommand command, CancellationToken cancellationToken) =>
        await proposals.FindAsync(command.ProposalId, command.TeamSpaceId, cancellationToken) ?? throw new ProposalNotFoundException(command.ProposalId);

    private async Task CancelAsync(CancelAutomaticAcceptanceCommand command, CancellationToken cancellationToken)
    {
        var proposal = await FoundAsync(command, cancellationToken);
        CancelledAcceptance cancelled = proposal.CancellationOf(command.Key,
            new DecisionStamp(command.Reviewer, journal.Now()), command.WithdrawalId, filter);
        // The withdrawal proposal is the first write, saved under the identifier of the command: a retry after a failure
        // replaces it, never duplicates it. The journal entry and the proposal follow, each under a budget of its own.
        using (WriteBudget withdrawalBudget = WriteBudget.After(cancellationToken))
        {
            if (cancelled.Withdrawal is { } withdrawal)
            {
                await unitOfWork.CommitAsync(withdrawal, withdrawalBudget.Token);
            }
        }

        using (WriteBudget journalBudget = new())
        {
            await journal.RecordAsync(command.TeamSpaceId, cancelled.Decided, journalBudget.Token);
        }

        proposal.CancelAutomaticAcceptance(cancelled);
        using WriteBudget proposalBudget = new();
        await unitOfWork.CommitAsync(proposal, proposalBudget.Token);
    }
}
