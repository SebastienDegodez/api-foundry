using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="RejectProposedContractCommand"/>: the proposed contract is rejected, with the reason given or none,
/// and the decision is kept in the team space's decision journal (E1.13); the flow stays without a contract (FR-107). A
/// contract already decided is refused (<see cref="ProposedContractAlreadyDecidedException"/>).
/// </summary>
public sealed class RejectProposedContractUseCase(IProposedContractRepository proposedContracts, IDecisionJournalGateway journal, IDecisionClock clock)
{
    private readonly ProposedContractDecisions decisions = new(proposedContracts, journal, clock);

    public ProposedContractViewModel Handle(RejectProposedContractCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        return decisions.Take(command.TeamSpaceId, command.Id, command.Reviewer, (contract, stamp) => contract.Reject(command.Reason, stamp));
    }
}
