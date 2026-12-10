using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// A person's decision on a proposed contract of their team space (FR-107, E1.13): the contract decides, stamped with its
/// reviewer and the time of the clock, the decision is appended to the team space's decision journal, then the contract is
/// kept: a decision the journal could not keep is never kept (PRD §11 Audit). A refused decision appends nothing. Nothing
/// else happens: no pull request, no contract published (decision Q1).
/// </summary>
internal sealed class ProposedContractDecisions(IProposedContractRepository proposedContracts, IDecisionJournalGateway journal, IDecisionClock clock)
{
    internal ProposedContractViewModel Take(TeamSpaceId teamSpaceId, string id, Reviewer reviewer,
        Func<ProposedContract, DecisionStamp, ProposalItemDecided> decision)
    {
        var contractId = new ProposedContractId(id);
        var contract = proposedContracts.Find(contractId, teamSpaceId) ?? throw new ProposedContractNotFoundException(contractId);
        journal.Record(teamSpaceId, decision(contract, new DecisionStamp(reviewer, clock.Now())));
        proposedContracts.Save(contract);
        return ProposedContractReading.Whole(contract);
    }
}
