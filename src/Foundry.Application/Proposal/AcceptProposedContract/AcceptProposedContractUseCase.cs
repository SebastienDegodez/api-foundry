using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="AcceptProposedContractCommand"/>: the proposed contract is accepted and the decision is kept in the
/// team space's decision journal (E1.13); nothing else happens: no pull request, no contract published (FR-107). A contract
/// already decided is refused (<see cref="ProposedContractAlreadyDecidedException"/>). The entry point reads the contract
/// back with <see cref="RetrieveProposedContractUseCase"/>.
/// </summary>
public sealed class AcceptProposedContractUseCase(
    IProposedContractRepository proposedContracts, IDecisionJournalGateway journal, IDecisionClock clock)
{
    public void Handle(AcceptProposedContractCommand command)
    {
        var contract = proposedContracts.Find(command.Id, command.TeamSpaceId)
            ?? throw new ProposedContractNotFoundException(command.Id);
        var stamp = new DecisionStamp(command.Reviewer, clock.Now());
        journal.Record(command.TeamSpaceId, contract.Accept(stamp));
        proposedContracts.Save(contract);
    }
}
