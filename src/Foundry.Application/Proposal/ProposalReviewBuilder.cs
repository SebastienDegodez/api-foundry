using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>Listens to what a proposal tells about itself and builds its review.</summary>
internal sealed class ProposalReviewBuilder : IProposalDescription
{
    private readonly AcceptanceSetting acceptance;
    private readonly List<ProposalReviewViewModel.Item> items = [];
    private readonly List<ProposalReviewViewModel.Notice> notices = [];
    private IReadOnlyList<ProposalNote> notes = [];
    private ProposalId? proposalId;
    private ProposedContent? content;
    private SourceContract? contract;
    private int pendingCount;
    private bool approved;

    /// <summary>A builder that holds each item's score against that threshold (E4.3).</summary>
    internal ProposalReviewBuilder(ReviewThreshold threshold)
        : this(new AcceptanceSetting(false, threshold))
    {
    }

    /// <summary>A builder that also tells whether the team space allows automatic acceptance (E4.3).</summary>
    internal ProposalReviewBuilder(AcceptanceSetting acceptance)
    {
        this.acceptance = acceptance;
    }

    public void IdentifiedBy(ProposalId id)
    {
        proposalId = id;
    }

    public void Content(ProposedContent proposedContent)
    {
        content = proposedContent;
    }

    public void Contract(SourceContract sourceContract)
    {
        contract = sourceContract;
    }

    public void Item(ReviewItemKey key, Provenance provenance, Decision decision)
    {
        items.Add(new ProposalReviewViewModel.Item(key, provenance.Technique(), provenance.Algorithm(), decision,
            provenance.Values(), provenance.Notes(), provenance.Scenario(), provenance.RepresentedCalls(),
            provenance.Confidence(), provenance.Confidence().IsBelow(acceptance.Threshold.Value)));
    }

    public void Notice(Notice notice)
    {
        notices.Add(new ProposalReviewViewModel.Notice(notice.Operation, notice.Reason));
    }

    public void Notes(IReadOnlyList<ProposalNote> proposalNotes)
    {
        notes = proposalNotes;
    }

    public void Pending(int count)
    {
        pendingCount = count;
    }

    public void Approved(bool isApproved)
    {
        approved = isApproved;
    }

    /// <summary>The review, with what <paramref name="protocols"/> says of the contract the proposal is designed from; calls without one.</summary>
    internal ProposalReviewViewModel Build(IContractProtocols protocols)
    {
        return Build() with { Protocol = contract is null ? ContractProtocol.Rest : protocols.Of(contract) };
    }

    internal ProposalReviewViewModel Build()
    {
        return new ProposalReviewViewModel(proposalId!, content!.Subject, [.. content.Files()], [.. items],
            content.Report().Gaps, pendingCount, approved, [.. notices], [.. notes], acceptance.Threshold.Value,
            !acceptance.Threshold.Valid, acceptance.Allowed);
    }
}
