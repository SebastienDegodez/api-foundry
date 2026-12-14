using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// The approval of a proposal: what it would let out and, once approved, the snapshot of exactly what the checks
/// read (P-I2, P-I5, P-I6), without the examples of the rejected items (E1.13).
/// </summary>
internal sealed class Approval
{
    private DeliveryDraft draft;
    private ApprovedSnapshot? snapshot;

    internal Approval(ProposedDelivery proposed)
    {
        draft = new DeliveryDraft(proposed, null);
    }

    internal void Approve(IRejectionFilter filter, IReadOnlyList<ReviewItemKey> rejected,
        Func<PullRequestText> generated, IDeliveryChecks checks)
    {
        DeliveryCandidate candidate = draft.Candidate(filter, rejected, generated);
        checks.Check(candidate).RequireDeliverable(candidate);
        snapshot = new ApprovedSnapshot(candidate.Content);
    }

    internal void Approve(DeliveryCandidate candidate, CheckReport report)
    {
        report.RequireDeliverable(candidate);
        snapshot = new ApprovedSnapshot(candidate.Content);
    }

    internal DeliveryCandidate Candidate(IRejectionFilter filter, IReadOnlyList<ReviewItemKey> rejected,
        Func<PullRequestText> generated)
    {
        return draft.Candidate(filter, rejected, generated);
    }

    internal ConformanceFindings Judge(ReviewItemKey key, ValueEdit edit, IValueConformance conformance)
    {
        return conformance.Judge(draft.Proposed, key, edit);
    }

    internal void Correct(Func<ProposedFiles, ProposedFiles> rewrite)
    {
        draft = draft.Corrected(rewrite);
    }

    internal void Edit(PullRequestText text)
    {
        if (IsApproved())
        {
            throw new PullRequestDescriptionFrozenException();
        }

        draft = draft.DescribedAs(text);
    }

    internal ProposedDelivery Withdrawal(IRejectionFilter filter, IReadOnlyList<ReviewItemKey> withdrawn)
    {
        ProposedContent approved = ApprovedSnapshot().Content.Content;
        return new ProposedDelivery(
            new ProposedContent(approved.Subject, filter.WithoutRejected(approved.Files(), withdrawn),
                new CoverageReport([])),
            draft.Proposed.Contract);
    }

    internal ApiIdentity Api()
    {
        return draft.Api();
    }

    internal bool IsApproved()
    {
        return snapshot is not null;
    }

    internal ArchiveName? Delivery()
    {
        return snapshot?.ArchiveName();
    }

    internal ApprovedSnapshot ApprovedSnapshot()
    {
        return snapshot ?? throw new ArchiveUnavailableException();
    }

    internal void DescribeTo(IProposalDescription description)
    {
        description.Content(draft.Proposed.Proposed);
        if (draft.Proposed.Contract is { } contract)
        {
            description.Contract(contract);
        }

        description.Approved(IsApproved());
        if (snapshot is not null)
        {
            description.ApprovedPullRequestText(snapshot.Description());
            return;
        }

        if (draft.Edited is { } edited)
        {
            description.PullRequestText(edited);
        }
    }

    internal void RecordTo(IProposalRecording recording)
    {
        recording.Delivery(draft.Proposed);
        if (draft.Edited is { } edited)
        {
            recording.Edited(edited);
        }

        if (snapshot is not null)
        {
            recording.Approved(snapshot.Content);
        }
    }

    internal static Approval Recalled(DeliveryDraft draft, ApprovedSnapshot? snapshot)
    {
        Approval approval = new(draft.Proposed);
        approval.draft = draft;
        approval.snapshot = snapshot;
        return approval;
    }
}
