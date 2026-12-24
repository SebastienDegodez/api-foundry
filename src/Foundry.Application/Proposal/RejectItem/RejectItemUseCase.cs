using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RejectItemCommand"/>: the proposal rejects the item and is committed; the rejection is journaled
/// with its reviewer, reason and time (E1.13).
/// </summary>
public sealed class RejectItemUseCase(
    IProposalAccess proposals, IUnitOfWork unitOfWork, IDecisionJournalGateway journal, IDecisionClock clock)
{
    public async Task HandleAsync(RejectItemCommand command, CancellationToken cancellationToken)
    {
        var verdict = Verdict.Rejected(command.Reason);
        var proposal = await proposals.ToChangeAsync(command.ProposalId, command.TeamSpaceId, cancellationToken);
        var stamp = new DecisionStamp(command.Reviewer, clock.Now());
        ProposalItemDecided decided = proposal.Decide(command.Key, new Ruling(verdict, stamp));
        await journal.RecordAsync(command.TeamSpaceId, decided, cancellationToken);
        await unitOfWork.CommitAsync(proposal, cancellationToken);
    }
}
