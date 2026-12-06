using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// What decides what may leave Foundry (E1.10, E1.13): the examples of rejected items taken out, the pull request text
/// written, the checks run. The preview, the published verdict, the approval and a pipeline's export read the same
/// candidate through it, and the approval freezes exactly what the checks read (P-I5).
/// </summary>
public sealed class DeliveryGate(IRejectionFilter rejectionFilter, PullRequestDescriptions descriptions, IDeliveryChecks checks)
{
    /// <summary>What would leave now: the files and the pull request text.</summary>
    public DeliveryCandidate Candidate(DomainProposal proposal, TeamSpaceId teamSpace)
    {
        return proposal.DeliveryCandidate(rejectionFilter, descriptions.Writer(teamSpace));
    }

    /// <summary>The report of the checks on what would leave now.</summary>
    public CheckReport Check(DomainProposal proposal, TeamSpaceId teamSpace)
    {
        return checks.Check(Candidate(proposal, teamSpace));
    }

    /// <summary>
    /// What a pipeline generation lets out: the content of the candidate, once the checks found no failure in it (P-I5);
    /// nothing is frozen (E1.6).
    /// </summary>
    public DeliveryContent Export(DomainProposal proposal, TeamSpaceId teamSpace)
    {
        return Candidate(proposal, teamSpace).CheckedWith(checks);
    }

    /// <summary>Approves: the checks run on what would leave, and exactly that is frozen.</summary>
    public void Approve(DomainProposal proposal, TeamSpaceId teamSpace)
    {
        proposal.Approve(rejectionFilter, descriptions.Writer(teamSpace), checks);
    }

    /// <summary>The snapshot a pull request leaves from: approves first, as <see cref="Approve"/> does, only when nobody approved yet (P-I7).</summary>
    public ApprovedSnapshot ApprovedForDelivery(DomainProposal proposal, TeamSpaceId teamSpace)
    {
        return proposal.ApprovedForDelivery(rejectionFilter, descriptions.Writer(teamSpace), checks);
    }
}
