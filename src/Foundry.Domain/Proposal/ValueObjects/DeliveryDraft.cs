using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// What an approval would let out: what the submission gave and the pull request text a person wrote, if any
/// (E1.10).
/// </summary>
internal sealed record DeliveryDraft(ProposedDelivery Proposed, PullRequestText? Edited)
{
    internal DeliveryDraft Corrected(Func<ProposedFiles, ProposedFiles> rewrite)
    {
        return new DeliveryDraft(Proposed.Delivering(rewrite(Proposed.Files())), Edited);
    }

    internal DeliveryDraft DescribedAs(PullRequestText text)
    {
        return new DeliveryDraft(Proposed, text);
    }

    internal ApiIdentity Api()
    {
        return Proposed.Api();
    }

    internal DeliveryCandidate Candidate(IRejectionFilter filter, IReadOnlyList<ReviewItemKey> rejected,
        Func<PullRequestText> generated)
    {
        return Proposed.Outgoing(filter.WithoutRejected(Proposed.Files(), rejected), Edited ?? generated());
    }
}
