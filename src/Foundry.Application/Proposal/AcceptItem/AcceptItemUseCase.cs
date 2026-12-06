using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="AcceptItemCommand"/>: the proposal accepts the item and is committed; the acceptance is journaled
/// with its reviewer and time (E1.13).
/// </summary>
public sealed class AcceptItemUseCase(IProposalRepository proposals, IUnitOfWork unitOfWork, IDecisionJournalGateway journal, IDecisionClock clock)
{
    private readonly ItemDecisions decisions = new(proposals, unitOfWork, journal, clock);

    public void Handle(AcceptItemCommand command)
    {
        decisions.Decide(command.ProposalId, command.TeamSpaceId, command.Key, Verdict.Accepted(), command.Reviewer);
    }
}
