using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="AcceptProposedContractCommand"/>, for a user who may change the team space
/// (<see cref="IUserAuthorization.RequireChange(TeamSpaceId)"/>, A2.2) and is no agent (<see cref="IUserAuthorization.RequireReviewer"/>, A6.8): the proposed contract is accepted and the decision is kept in the
/// team space's decision journal (E1.13); nothing else happens: no pull request, no contract published (FR-107). A contract
/// already decided is refused (<see cref="ProposedContractAlreadyDecidedException"/>). The entry point reads the contract
/// back with <see cref="RetrieveProposedContractUseCase"/>.
/// </summary>
public sealed class AcceptProposedContractUseCase(
    IProposedContractRepository proposedContracts, IDecisionJournalGateway journal, IDecisionClock clock, IUserAuthorization user)
{
    public async Task HandleAsync(AcceptProposedContractCommand command, CancellationToken cancellationToken)
    {
        user.RequireChange(command.TeamSpaceId);
        user.RequireReviewer();
        var contract = await proposedContracts.FindAsync(command.Id, command.TeamSpaceId, cancellationToken)
            ?? throw new ProposedContractNotFoundException(command.Id);
        var stamp = new DecisionStamp(command.Reviewer, clock.Now());
        await journal.RecordAsync(command.TeamSpaceId, contract.Accept(stamp), cancellationToken);
        await proposedContracts.SaveAsync(contract, cancellationToken);
    }
}
