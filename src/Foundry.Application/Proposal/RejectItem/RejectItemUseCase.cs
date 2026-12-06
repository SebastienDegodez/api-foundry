using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RejectItemCommand"/>: the proposal rejects the item and is committed; the rejection is journaled
/// with its reviewer, reason and time (E1.13).
/// </summary>
public sealed class RejectItemUseCase(IProposalRepository proposals, IUnitOfWork unitOfWork, IDecisionJournalGateway journal, IDecisionClock clock)
{
    private readonly ItemDecisions decisions = new(proposals, unitOfWork, journal, clock);

    public void Handle(RejectItemCommand command)
    {
        decisions.Decide(command.ProposalId, command.TeamSpaceId, command.Key, Verdict.Rejected(command.Reason), command.Reviewer);
    }
}
