using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="AcceptItemCommand"/>: the proposal accepts the item and is committed; the acceptance is journaled
/// with its reviewer and time (E1.13).
/// </summary>
public sealed class AcceptItemUseCase(
    IProposalAccess proposals, IUnitOfWork unitOfWork, IDecisionJournalGateway journal, IDecisionClock clock)
{
    public async Task HandleAsync(AcceptItemCommand command, CancellationToken cancellationToken)
    {
        var verdict = Verdict.Accepted();
        var proposal = await proposals.ToTakeFurtherAsync(command.ProposalId, command.TeamSpaceId, cancellationToken);
        var stamp = new DecisionStamp(command.Reviewer, clock.Now());
        ProposalItemDecided decided = proposal.Decide(command.Key, new Ruling(verdict, stamp));
        await journal.RecordAsync(command.TeamSpaceId, decided, cancellationToken);
        await unitOfWork.CommitAsync(proposal, cancellationToken);
    }
}
