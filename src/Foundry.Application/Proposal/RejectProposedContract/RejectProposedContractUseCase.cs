using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RejectProposedContractCommand"/>: the proposed contract is rejected, with the reason given or none,
/// and the decision is kept in the team space's decision journal (E1.13); the flow stays without a contract (FR-107). A
/// contract already decided is refused (<see cref="ProposedContractAlreadyDecidedException"/>).
/// </summary>
public sealed class RejectProposedContractUseCase(
    IProposedContractRepository proposedContracts, IDecisionJournalGateway journal, IDecisionClock clock)
{
    public ProposedContractViewModel Handle(RejectProposedContractCommand command)
    {
        var contractId = new ProposedContractId(command.Id);
        var contract = proposedContracts.Find(contractId, command.TeamSpaceId)
            ?? throw new ProposedContractNotFoundException(contractId);
        var stamp = new DecisionStamp(command.Reviewer, clock.Now());
        journal.Record(command.TeamSpaceId, contract.Reject(command.Reason, stamp));
        proposedContracts.Save(contract);
        return ProposedContractReading.Whole(contract);
    }
}
