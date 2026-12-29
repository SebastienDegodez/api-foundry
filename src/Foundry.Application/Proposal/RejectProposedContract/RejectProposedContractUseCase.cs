using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RejectProposedContractCommand"/>, for a user who may change the team space
/// (<see cref="IUserAuthorization.RequireChange(TeamSpaceId)"/>, A2.2) and is no agent (<see cref="IUserAuthorization.RequireReviewer"/>, A6.8): the proposed contract is rejected, with the reason given or none,
/// and the decision is kept in the team space's decision journal (E1.13); the flow stays without a contract (FR-107). A
/// contract already decided is refused (<see cref="ProposedContractAlreadyDecidedException"/>). The entry point reads the
/// contract back with <see cref="RetrieveProposedContractUseCase"/>.
/// </summary>
public sealed class RejectProposedContractUseCase(
    IProposedContractRepository proposedContracts, IDecisionJournalGateway journal, IDecisionClock clock, IUserAuthorization user)
{
    public async Task HandleAsync(RejectProposedContractCommand command, CancellationToken cancellationToken)
    {
        user.RequireChange(command.TeamSpaceId);
        user.RequireReviewer();
        var contract = await proposedContracts.FindAsync(command.Id, command.TeamSpaceId, cancellationToken)
            ?? throw new ProposedContractNotFoundException(command.Id);
        var stamp = new DecisionStamp(command.Reviewer, clock.Now());
        await journal.RecordAsync(command.TeamSpaceId, contract.Reject(command.Reason, stamp), cancellationToken);
        await proposedContracts.SaveAsync(contract, cancellationToken);
    }
}
