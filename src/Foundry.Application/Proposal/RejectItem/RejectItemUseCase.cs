using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RejectItemCommand"/>: the proposal rejects the item and is committed; the rejection is journaled
/// with its reviewer, reason and time (E1.13).
/// </summary>
public sealed class RejectItemUseCase(
    IProposalRepository proposals, IUnitOfWork unitOfWork, IDecisionJournalGateway journal, IDecisionClock clock)
{
    public void Handle(RejectItemCommand command)
    {
        var verdict = Verdict.Rejected(command.Reason);
        var proposal = proposals.Find(command.ProposalId, command.TeamSpaceId)
            ?? throw new ProposalNotFoundException(command.ProposalId);
        var stamp = new DecisionStamp(command.Reviewer, clock.Now());
        ProposalItemDecided decided = proposal.Decide(command.Key, new Ruling(verdict, stamp));
        journal.Record(command.TeamSpaceId, decided);
        unitOfWork.Commit(proposal);
    }
}
