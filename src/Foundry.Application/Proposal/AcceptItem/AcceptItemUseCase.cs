using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="AcceptItemCommand"/>: the proposal accepts the item and is committed; the acceptance is journaled
/// with its reviewer and time (E1.13).
/// </summary>
public sealed class AcceptItemUseCase(
    IProposalRepository proposals, IUnitOfWork unitOfWork, IDecisionJournalGateway journal, IDecisionClock clock)
{
    public void Handle(AcceptItemCommand command)
    {
        var verdict = Verdict.Accepted();
        var proposal = proposals.Find(command.ProposalId, command.TeamSpaceId)
            ?? throw new ProposalNotFoundException(command.ProposalId);
        var stamp = new DecisionStamp(command.Reviewer, clock.Now());
        ProposalItemDecided decided = proposal.Decide(command.Key, new Ruling(verdict, stamp));
        journal.Record(command.TeamSpaceId, decided);
        unitOfWork.Commit(proposal);
    }
}
