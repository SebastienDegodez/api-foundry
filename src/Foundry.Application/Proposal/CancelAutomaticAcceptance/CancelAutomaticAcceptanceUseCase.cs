using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="CancelAutomaticAcceptanceCommand"/> (E4.3, PRD §11 Audit): the proposal appends the cancellation to
/// the team space's journal with the person who cancelled, then cancels the automatic acceptance of the item, under its
/// lock; then the withdrawal proposal, when the proposal was already approved, and the proposal are committed, under the
/// lock the automatic merge of the same proposal takes too, so neither interleaves with the other. An item already
/// withdrawn is refused with <see cref="AutomaticAcceptanceNotFoundException"/>, so one acceptance is never withdrawn
/// twice. Nothing is written to any repository: a person delivers the withdrawal. The entry point reads the withdrawal
/// back with <see cref="RetrieveWithdrawalUseCase"/>.
/// </summary>
public sealed class CancelAutomaticAcceptanceUseCase
{
    private readonly IProposalRepository proposals;
    private readonly IUnitOfWork unitOfWork;
    private readonly IDecisionJournalGateway journal;
    private readonly IDecisionClock clock;
    private readonly IRejectionFilter filter;
    private readonly ProposalLocks locks;

    public CancelAutomaticAcceptanceUseCase(IProposalRepository proposals, IUnitOfWork unitOfWork,
        IDecisionJournalGateway journal, IDecisionClock clock, IRejectionFilter filter)
        : this(proposals, unitOfWork, journal, clock, filter, new ProposalLocks())
    {
    }

    /// <summary>
    /// A cancellation that waits for the automatic merge of the same proposal, which shares these locks, and that merge
    /// for it (E4.3).
    /// </summary>
    public CancelAutomaticAcceptanceUseCase(IProposalRepository proposals, IUnitOfWork unitOfWork,
        IDecisionJournalGateway journal, IDecisionClock clock, IRejectionFilter filter, ProposalLocks locks)
    {
        this.locks = locks;
        this.proposals = proposals;
        this.unitOfWork = unitOfWork;
        this.journal = journal;
        this.clock = clock;
        this.filter = filter;
    }

    /// <summary>Cancels the automatic acceptance; commits the withdrawal proposal under the given identifier, when the proposal was already approved.</summary>
    public void Handle(CancelAutomaticAcceptanceCommand command)
    {
        locks.Run(command.ProposalId, command.TeamSpaceId, () => Cancel(command));
    }

    private void Cancel(CancelAutomaticAcceptanceCommand command)
    {
        var proposal = proposals.Find(command.ProposalId, command.TeamSpaceId)
            ?? throw new ProposalNotFoundException(command.ProposalId);
        CancelledAcceptance cancelled = proposal.CancelAutomaticAcceptance(command.Key,
            new DecisionStamp(command.Reviewer, clock.Now()), command.WithdrawalId, filter,
            decided => journal.Record(command.TeamSpaceId, decided));
        if (cancelled.Withdrawal is { } withdrawal)
        {
            unitOfWork.Commit(withdrawal);
        }

        unitOfWork.Commit(proposal);
    }
}
