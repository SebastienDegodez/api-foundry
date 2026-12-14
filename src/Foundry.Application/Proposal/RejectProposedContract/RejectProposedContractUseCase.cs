using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RejectProposedContractCommand"/>: the proposed contract is rejected, with the reason given or none,
/// and the decision is kept in the team space's decision journal (E1.13); the flow stays without a contract (FR-107). A
/// contract already decided is refused (<see cref="ProposedContractAlreadyDecidedException"/>). The entry point reads the
/// contract back with <see cref="RetrieveProposedContractUseCase"/>.
/// </summary>
public sealed class RejectProposedContractUseCase(
    IProposedContractRepository proposedContracts, IDecisionJournalGateway journal, IDecisionClock clock)
{
    public void Handle(RejectProposedContractCommand command)
    {
        var contract = proposedContracts.Find(command.Id, command.TeamSpaceId)
            ?? throw new ProposedContractNotFoundException(command.Id);
        var stamp = new DecisionStamp(command.Reviewer, clock.Now());
        journal.Record(command.TeamSpaceId, contract.Reject(command.Reason, stamp));
        proposedContracts.Save(contract);
    }
}
