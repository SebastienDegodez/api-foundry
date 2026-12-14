using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

using ProposalAggregate = Foundry.Domain.Proposal.Proposal;

/// <summary>
/// Rebuilds a proposal from what a store kept of its <see cref="IProposalRecording"/> (EP-008-S06): the same
/// identity, delivery, text, approval, items with their decisions, notes and notices. Told the calls in the
/// recording's order, it gives the proposal; one that misses its identity or its delivery is refused.
/// </summary>
public sealed class ProposalRecall : IProposalRecording
{
    private readonly RecalledContent content = new();
    private ProposalIdentity? identity;

    public void Identity(ProposalId id, TeamSpaceId teamSpaceId)
    {
        identity = new ProposalIdentity(id, teamSpaceId);
    }

    public void Delivery(ProposedDelivery proposed)
    {
        content.Approval.Delivery(proposed);
    }

    public void Edited(PullRequestText text)
    {
        content.Approval.Edited(text);
    }

    public void Approved(DeliveryContent content)
    {
        this.content.Approval.Approved(content);
    }

    public void Item(ReviewItemKey key, Provenance provenance, Severity severity, Decision decision)
    {
        content.Material.Item(ReviewItem.Recalled(key, new ProposedChange(provenance, severity), decision));
    }

    public void Notes(IReadOnlyList<ProposalNote> notes)
    {
        content.Material.Reports.Notes = notes;
    }

    public void Notices(IReadOnlyList<Notice> notices)
    {
        content.Material.Reports.Notices = notices;
    }

    public ProposalAggregate Proposal()
    {
        // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
        return ProposalAggregate.Recalled(
            identity ?? throw new InvalidOperationException("A proposal needs its identity"), content.Reviewed());
    }

    private sealed class RecalledContent
    {
        internal RecalledApproval Approval { get; } = new();

        internal RecalledMaterial Material { get; } = new();

        internal ReviewedContent Reviewed()
        {
            return new ReviewedContent(Material.ToMaterial(), Approval.ToApproval());
        }
    }

    private sealed class RecalledApproval
    {
        private DeliveryDraft? draft;
        private ApprovedSnapshot? snapshot;

        internal void Delivery(ProposedDelivery proposed)
        {
            draft = new DeliveryDraft(proposed, null);
        }

        internal void Edited(PullRequestText text)
        {
            draft = Draft().DescribedAs(text);
        }

        internal void Approved(DeliveryContent approved)
        {
            snapshot = new ApprovedSnapshot(approved);
        }

        internal Approval ToApproval()
        {
            return Approval.Recalled(Draft(), snapshot);
        }

        private DeliveryDraft Draft()
        {
            // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
            return draft ?? throw new InvalidOperationException("A proposal needs its delivery");
        }
    }

    private sealed class RecalledMaterial
    {
        private readonly List<ReviewItem> items = [];

        internal RecalledReports Reports { get; } = new();

        internal void Item(ReviewItem item)
        {
            items.Add(item);
        }

        internal ReviewMaterial ToMaterial()
        {
            return new ReviewMaterial(new ReviewItems(items),
                new ProducerReports(new ProposalNotes(Reports.Notes), new Notices(Reports.Notices)));
        }
    }

    private sealed class RecalledReports
    {
        internal IReadOnlyList<ProposalNote> Notes { get; set; } = [];

        internal IReadOnlyList<Notice> Notices { get; set; } = [];
    }
}
