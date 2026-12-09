using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// What a submission gives for delivery: the proposed content and the contract it is designed from, when its
/// producer gave it (E1.10).
/// </summary>
public sealed record ProposedDelivery(ProposedContent Proposed, SourceContract? Contract)
{
    public ProposedFiles Files()
    {
        return Proposed.Files();
    }

    internal ApiIdentity Api()
    {
        return Proposed.Api();
    }

    internal ProposedDelivery Delivering(ProposedFiles files)
    {
        return new ProposedDelivery(Proposed.Delivering(files), Contract);
    }

    internal DeliveryCandidate Outgoing(ProposedFiles delivered, PullRequestText description)
    {
        return new DeliveryCandidate(new DeliveryContent(Proposed.Delivering(delivered), description), Contract);
    }
}
