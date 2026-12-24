using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="AcceptItemCommand"/>: the proposal accepts the item and is committed; the acceptance is journaled
/// with its reviewer and time (E1.13).
/// </summary>
public sealed class AcceptItemUseCase(
    IProposalRepository proposals, IUnitOfWork unitOfWork, IDecisionJournalGateway journal, IDecisionClock clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(AcceptItemCommand command, CancellationToken cancellationToken)
    {
        authorization.RequireChange(command.TeamSpaceId);
        var verdict = Verdict.Accepted();
        var proposal = await proposals.FindAsync(command.ProposalId, command.TeamSpaceId, cancellationToken)
            ?? throw new ProposalNotFoundException(command.ProposalId);
        var stamp = new DecisionStamp(command.Reviewer, clock.Now());
        ProposalItemDecided decided = proposal.Decide(command.Key, new Ruling(verdict, stamp));
        await journal.RecordAsync(command.TeamSpaceId, decided, cancellationToken);
        await unitOfWork.CommitAsync(proposal, cancellationToken);
    }
}
