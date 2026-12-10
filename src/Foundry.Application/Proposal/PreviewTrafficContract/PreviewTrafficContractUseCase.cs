using Foundry.Application.Shared.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="PreviewTrafficContractQuery"/> (E2.4, E1.10, FR-107): the consolidation of the flow by Test design, its
/// file name, the SHA-256 of its document and the verdict of the checks of E1.10 on it, as before any delivery, its whole
/// document read for secrets. A document with an operation that the checks let leave is proposed to the team space
/// (<see cref="ProposedContract"/>), its digest as its id, at the time of the clock, structure only
/// (<see cref="ProposedContractDraft"/>): the download then gives that very document. Previewing the same document again
/// finds the contract already proposed and changes nothing; traffic that changes the document proposes a new contract.
/// </summary>
public sealed class PreviewTrafficContractUseCase(
    ITrafficContractConsolidation consolidation,
    IDeliveryChecks checks,
    IProposedContractRepository proposedContracts,
    IDecisionClock clock)
{
    public TrafficContractPreview Preview(PreviewTrafficContractQuery query)
    {
        var contract = consolidation.Consolidate(new ConsolidateTrafficContractQuery(query.TeamSpaceId, query.Flow));
        var delivery = TrafficContractDelivery.Of(contract);
        string digest = ContractCorrections.Digest(contract.Document);
        var verdict = DeliveryVerdict.Of(checks.Check(delivery.Candidate()).ReadingItsContract());
        bool proposable = !contract.Empty && verdict.Deliverable;
        if (proposable)
        {
            Propose(query.TeamSpaceId, new ProposedContractId(digest), ProposedContractDraft.Of(contract, delivery));
        }

        return new TrafficContractPreview(contract, delivery.File(), digest, verdict, proposable ? digest : null);
    }

    private void Propose(TeamSpaceId teamSpaceId, ProposedContractId id, ProposedContractContent content)
    {
        if (proposedContracts.Find(id, teamSpaceId) is null)
        {
            proposedContracts.Save(ProposedContract.Propose(id, teamSpaceId, content, clock.Now()));
        }
    }
}
