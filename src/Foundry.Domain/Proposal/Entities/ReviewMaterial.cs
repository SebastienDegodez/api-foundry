using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// What a person reviews before approving: the items to decide on and what the producer reports alongside them, its
/// notes and notices, which take no decision.
/// </summary>
internal sealed class ReviewMaterial
{
    private readonly ReviewItems items;
    private readonly ProducerReports reports;

    internal ReviewMaterial(ReviewItems items, ProducerReports reports)
    {
        this.items = items;
        this.reports = reports;
    }

    internal void Decide(ReviewItemKey key, Decision decision)
    {
        items.Decide(key, decision);
    }

    internal DecisionReason ReasonFor(ReviewItemKey key, Correction correction)
    {
        return items.ReasonFor(key, correction);
    }

    internal void RequireTraced(ReviewItemKey key, CorrectedPath path)
    {
        items.RequireTraced(key, path);
    }

    internal void Correct(ReviewItemKey key, Correction correction)
    {
        items.Correct(key, correction);
    }

    internal IReadOnlyList<ProposalItemDecided> AcceptAutomatically(AcceptanceRule rule,
        Func<ItemVerdict, ProposalItemDecided> record)
    {
        return items.AcceptAutomatically(rule, record);
    }

    internal IReadOnlyList<ItemVerdict> AutomaticVerdicts(AcceptanceRule rule)
    {
        return items.AutomaticVerdicts(rule);
    }

    internal void RequirePending(ReviewItemKey key)
    {
        items.RequirePending(key);
    }

    internal void AcceptAutomatically(ReviewItemKey key)
    {
        items.AcceptAutomatically(key);
    }

    internal void RequireAutomaticallyAccepted(ReviewItemKey key)
    {
        items.RequireAutomaticallyAccepted(key);
    }

    internal void CancelAutomaticAcceptance(ReviewItemKey key)
    {
        items.CancelAutomaticAcceptance(key);
    }

    internal void Withdraw(ReviewItemKey key)
    {
        items.Withdraw(key);
    }

    internal IReadOnlyList<ReviewItemKey> Withdrawn()
    {
        return items.Withdrawn();
    }

    internal MergeStopCause? AutomaticMergeHold()
    {
        if (!items.AllAutomaticallyAccepted())
        {
            return MergeStopCause.NotAcceptedByRule;
        }

        return reports.AutomaticMergeHold();
    }

    internal IReadOnlyList<ReviewItemKey> Keys()
    {
        return items.Keys();
    }

    internal IReadOnlyList<ReviewItemKey> Delivered()
    {
        return items.Delivered();
    }

    internal IReadOnlyList<DeliveredExample> DeliveredExamples(ApiIdentity api, ItemReviewers reviewers)
    {
        return items.DeliveredExamples(api, reviewers);
    }

    internal IReadOnlyList<ReviewItemKey> Rejected()
    {
        return items.Rejected();
    }

    internal int PendingCount()
    {
        return items.PendingCount();
    }

    internal void DescribeTo(IProposalDescription description)
    {
        reports.DescribeNotesTo(description);
        items.DescribeTo(description);
        reports.DescribeNoticesTo(description);
    }

    internal void RecordTo(IProposalRecording recording)
    {
        items.RecordTo(recording);
        reports.RecordTo(recording);
    }
}
