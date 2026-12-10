using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// Aggregate root: the contract Foundry deduced from the traffic of a flow without a contract, kept for the team space that
/// owns the flow, dated, structure only (FR-107, NFR-02), then accepted or rejected once by a person of the team (E1.13).
/// Accepting it changes its state only: no pull request, no contract published (FR-107, decision Q1).
/// </summary>
public sealed class ProposedContract
{
    private readonly ProposedContractIdentity identity;
    private readonly ContractReview review;

    private ProposedContract(ProposedContractIdentity identity, ContractReview review)
    {
        this.identity = identity;
        this.review = review;
    }

    /// <summary>A contract proposed at that time, pending a decision.</summary>
    public static ProposedContract Propose(ProposedContractId id, TeamSpaceId teamSpaceId, ProposedContractContent content,
        DateTimeOffset proposedAt)
    {
        return Recall(id, teamSpaceId, content, ReviewTimeline.ProposedOn(proposedAt));
    }

    /// <summary>A proposed contract as it was recorded, rebuilt by whoever kept it.</summary>
    public static ProposedContract Recall(ProposedContractId id, TeamSpaceId teamSpaceId, ProposedContractContent content,
        ReviewTimeline timeline)
    {
        return new ProposedContract(new ProposedContractIdentity(id, teamSpaceId), new ContractReview(content, timeline));
    }

    public bool IsIdentifiedBy(ProposedContractId id, TeamSpaceId teamSpaceId)
    {
        return identity.Equals(new ProposedContractIdentity(id, teamSpaceId));
    }

    public bool BelongsTo(TeamSpaceId teamSpaceId)
    {
        return identity.BelongsTo(teamSpaceId);
    }

    public bool SharesIdentityWith(ProposedContract other)
    {
        return identity.Equals(other.identity);
    }

    /// <summary>
    /// Accepts the contract (FR-107, E1.13): the decision, an item <c>*</c> named after the file of the contract, to keep in
    /// the team space's decision journal. A decided contract refuses any other decision.
    /// </summary>
    public ProposalItemDecided Accept(DecisionStamp stamp)
    {
        return review.Decide(identity.JournalProposal(), new Ruling(Verdict.Accepted(), stamp));
    }

    /// <summary>Rejects the contract, with the reason given or none (FR-107, E1.13): the flow stays without a contract.</summary>
    public ProposalItemDecided Reject(DecisionReason reason, DecisionStamp stamp)
    {
        return review.Decide(identity.JournalProposal(), new Ruling(Verdict.Rejected(reason), stamp));
    }

    public void RecordTo(IProposedContractRecording recording)
    {
        identity.RecordTo(recording);
        review.RecordTo(recording);
    }
}
