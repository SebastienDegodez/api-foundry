namespace Foundry.Domain.Proposal;

/// <summary>
/// What a proposed contract puts under review, and how its review goes: proposed at a time, then decided once (FR-107,
/// E1.13).
/// </summary>
internal sealed class ContractReview
{
    private readonly ProposedContractContent content;
    private ReviewTimeline timeline;

    internal ContractReview(ProposedContractContent content, ReviewTimeline timeline)
    {
        this.content = content;
        this.timeline = timeline;
    }

    /// <summary>The ruling, for the item the contract's file names; refused once the contract is decided.</summary>
    internal ProposalItemDecided Decide(ProposalId proposal, Ruling ruling)
    {
        timeline = timeline.Decided(ruling);
        return new ProposalItemDecided(new DecidedItem(proposal, content.Item()), ruling);
    }

    internal void RecordTo(IProposedContractRecording recording)
    {
        recording.Content(content);
        recording.Timeline(timeline);
    }
}
