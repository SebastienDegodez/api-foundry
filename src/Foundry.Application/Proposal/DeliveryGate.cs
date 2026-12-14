using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// What decides what may leave Foundry (E1.10, E1.13): the examples of rejected items taken out, the pull request text
/// written, the checks run. The preview, the published verdict, the approval and a pipeline's export read the same
/// candidate through it, and the approval freezes exactly what the checks read (P-I5). Stateless: the parts come in as
/// arguments, taken from <see cref="IDeliverySources"/>.
/// </summary>
internal static class DeliveryGate
{
    /// <summary>What would leave now: the files and the pull request text.</summary>
    public static DeliveryCandidate Candidate(DomainProposal proposal, IRejectionFilter rejectionFilter, IPullRequestWriter writer)
    {
        return proposal.DeliveryCandidate(rejectionFilter, writer);
    }

    /// <summary>The report of the checks on what would leave now.</summary>
    public static CheckReport Check(DomainProposal proposal, IRejectionFilter rejectionFilter, IPullRequestWriter writer, IDeliveryChecks checks)
    {
        return checks.Check(Candidate(proposal, rejectionFilter, writer));
    }

    /// <summary>
    /// What a pipeline generation lets out: the content of the candidate, once the checks found no failure in it (P-I5);
    /// nothing is frozen (E1.6).
    /// </summary>
    public static DeliveryContent Export(DomainProposal proposal, IRejectionFilter rejectionFilter, IPullRequestWriter writer, IDeliveryChecks checks)
    {
        return Candidate(proposal, rejectionFilter, writer).CheckedWith(checks);
    }

    /// <summary>Approves: the checks run on what would leave, and exactly that is frozen.</summary>
    public static void Approve(DomainProposal proposal, IRejectionFilter rejectionFilter, IPullRequestWriter writer, IDeliveryChecks checks)
    {
        proposal.Approve(rejectionFilter, writer, checks);
    }

    /// <summary>The snapshot a pull request leaves from: approves first, as <see cref="Approve"/> does, only when nobody approved yet (P-I7).</summary>
    public static ApprovedSnapshot ApprovedForDelivery(DomainProposal proposal, IRejectionFilter rejectionFilter, IPullRequestWriter writer,
        IDeliveryChecks checks)
    {
        return proposal.ApprovedForDelivery(rejectionFilter, writer, checks);
    }

    /// <summary>What a pipeline generation lets out, the report of the checks read already, awaited by the use case.</summary>
    public static DeliveryContent Export(DeliveryCandidate candidate, CheckReport report)
    {
        return candidate.CheckedWith(new AwaitedChecks(report));
    }
}
