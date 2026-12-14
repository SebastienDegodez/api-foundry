namespace Foundry.Domain.Proposal;

/// <summary>
/// The content of a proposal under review: what a person reviews, its items, the notes and notices of its producer,
/// and its approval once every item is decided (P-I1, P-I2).
/// </summary>
internal sealed class ReviewedContent
{
    private readonly ReviewMaterial material;
    private readonly Approval approval;

    internal ReviewedContent(ReviewMaterial material, Approval approval)
    {
        this.material = material;
        this.approval = approval;
    }

    internal int PendingCount()
    {
        return material.PendingCount();
    }

    internal void Decide(ReviewItemKey key, Decision decision)
    {
        if (approval.IsApproved())
        {
            throw new ProposalAlreadyApprovedException();
        }

        material.Decide(key, decision);
    }

    internal Verdict Correct(ReviewItemKey key, Correction correction, IValueConformance conformance,
        Func<ProposedFiles, ProposedFiles> rewrite)
    {
        if (approval.IsApproved())
        {
            throw new ProposalAlreadyApprovedException();
        }

        DecisionReason reason = material.ReasonFor(key, correction);
        approval.Judge(key, correction.Edit(), conformance).RequireConforming(correction.Path);
        approval.Correct(rewrite);
        material.Correct(key, correction);
        return Verdict.Corrected(reason);
    }

    internal ConformanceFindings Judge(ReviewItemKey key, ValueEdit edit, IValueConformance conformance)
    {
        material.RequireTraced(key, edit.Path);
        return approval.Judge(key, edit, conformance);
    }

    internal IReadOnlyList<ProposalItemDecided> AcceptAutomatically(AcceptanceRule rule, Func<bool> deliverable,
        Func<ItemVerdict, ProposalItemDecided> record)
    {
        if (approval.IsApproved() || !deliverable())
        {
            return [];
        }

        return material.AcceptAutomatically(rule, record);
    }

    internal bool AwaitsApproval()
    {
        return !approval.IsApproved();
    }

    internal IReadOnlyList<ItemVerdict> AutomaticVerdicts(AcceptanceRule rule, bool deliverable)
    {
        return approval.IsApproved() || !deliverable ? [] : material.AutomaticVerdicts(rule);
    }

    internal void RequireAutomaticAcceptanceKeepable(ReviewItemKey key)
    {
        if (approval.IsApproved())
        {
            throw new ProposalAlreadyApprovedException();
        }

        material.RequirePending(key);
    }

    internal void AcceptAutomatically(ReviewItemKey key)
    {
        RequireAutomaticAcceptanceKeepable(key);
        material.AcceptAutomatically(key);
    }

    internal ProposedDelivery? WithdrawalOf(ReviewItemKey key, IRejectionFilter filter)
    {
        material.RequireAutomaticallyAccepted(key);
        if (!approval.IsApproved())
        {
            return null;
        }

        return approval.Withdrawal(filter, [.. material.Withdrawn(), key]);
    }

    internal void RequireCancellable(ReviewItemKey key, bool withdrawn)
    {
        if (approval.IsApproved() != withdrawn)
        {
            throw new ProposalChangedMeanwhileException();
        }

        material.RequireAutomaticallyAccepted(key);
    }

    internal void CancelAutomaticAcceptance(ReviewItemKey key, bool withdrawn)
    {
        RequireCancellable(key, withdrawn);
        CancelAutomaticAcceptance(key);
    }

    internal void CancelAutomaticAcceptance(ReviewItemKey key)
    {
        if (approval.IsApproved())
        {
            material.Withdraw(key);
            return;
        }

        material.CancelAutomaticAcceptance(key);
    }

    internal MergeStopCause? AutomaticMergeHold()
    {
        if (!approval.IsApproved())
        {
            return MergeStopCause.NotApproved;
        }

        return material.AutomaticMergeHold();
    }

    internal IReadOnlyList<ReviewItemKey> Keys()
    {
        return material.Keys();
    }

    internal IReadOnlyList<ReviewItemKey> Delivered()
    {
        return material.Delivered();
    }

    internal IReadOnlyList<DeliveredExample> DeliveredExamples(ItemReviewers reviewers)
    {
        return material.DeliveredExamples(approval.Api(), reviewers);
    }

    internal void Approve(IRejectionFilter filter, Func<PullRequestText> generated, IDeliveryChecks checks)
    {
        RequireNoPending();
        approval.Approve(filter, material.Rejected(), generated, checks);
    }

    internal DeliveryCandidate ApprovalCandidate(IRejectionFilter filter, Func<PullRequestText> generated)
    {
        RequireNoPending();
        return approval.Candidate(filter, material.Rejected(), generated);
    }

    internal void Approve(DeliveryCandidate candidate, CheckReport report)
    {
        RequireNoPending();
        approval.Approve(candidate, report);
    }

    internal bool IsApproved()
    {
        return approval.IsApproved();
    }

    private void RequireNoPending()
    {
        int pending = material.PendingCount();
        if (pending > 0)
        {
            throw new ApprovalRefusedException(pending);
        }
    }

    internal ApprovedSnapshot ApprovedForDelivery(IRejectionFilter filter, Func<PullRequestText> generated,
        IDeliveryChecks checks)
    {
        if (!approval.IsApproved())
        {
            Approve(filter, generated, checks);
        }

        return approval.ApprovedSnapshot();
    }

    internal DeliveryCandidate DeliveryCandidate(IRejectionFilter filter, Func<PullRequestText> generated)
    {
        return approval.Candidate(filter, material.Rejected(), generated);
    }

    internal void EditPullRequestDescription(PullRequestText text)
    {
        approval.Edit(text);
    }

    internal ArchiveName? Delivery()
    {
        return approval.Delivery();
    }

    internal ApprovedSnapshot ApprovedSnapshot()
    {
        return approval.ApprovedSnapshot();
    }

    internal void DescribeTo(IProposalDescription description)
    {
        approval.DescribeTo(description);
        material.DescribeTo(description);
    }

    internal void RecordTo(IProposalRecording recording)
    {
        approval.RecordTo(recording);
        material.RecordTo(recording);
    }
}
