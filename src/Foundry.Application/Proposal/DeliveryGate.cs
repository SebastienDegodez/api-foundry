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

    /// <summary>What a pipeline generation lets out, the report of the checks read already, awaited by the use case.</summary>
    public static DeliveryContent Export(DeliveryCandidate candidate, CheckReport report)
    {
        return candidate.CheckedWith(new AwaitedChecks(report));
    }
}
