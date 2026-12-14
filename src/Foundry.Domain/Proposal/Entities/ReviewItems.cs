using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>The review items of one proposal, in submission order; their keys are unique (P-I3).</summary>
internal sealed class ReviewItems
{
    private readonly IReadOnlyList<ReviewItem> items;

    internal ReviewItems(IReadOnlyList<ReviewItem> items)
    {
        if (items.FirstOrDefault(item => Occurrences(items, item) > 1) is { } duplicate)
        {
            throw duplicate.DuplicateRefusal();
        }

        this.items = [.. items];
    }

    private static long Occurrences(IReadOnlyList<ReviewItem> items, ReviewItem item)
    {
        return items.Count(other => other.SharesKeyWith(item));
    }

    internal void Decide(ReviewItemKey key, Decision decision)
    {
        Item(key).Decide(decision);
    }

    internal DecisionReason ReasonFor(ReviewItemKey key, Correction correction)
    {
        return Item(key).ReasonFor(correction);
    }

    internal void RequireTraced(ReviewItemKey key, CorrectedPath path)
    {
        Item(key).RequireTraced(path);
    }

    internal void Correct(ReviewItemKey key, Correction correction)
    {
        Item(key).Correct(correction);
    }

    private ReviewItem Item(ReviewItemKey key)
    {
        return items.FirstOrDefault(item => item.IsIdentifiedBy(key)) ?? throw new ReviewItemNotFoundException(key);
    }

    internal IReadOnlyList<ProposalItemDecided> AcceptAutomatically(AcceptanceRule rule,
        Func<ItemVerdict, ProposalItemDecided> record)
    {
        return [.. items.Where(item => item.IsAcceptedBy(rule))
            .Select(item => AcceptedOnceRecorded(item, record(item.AutomaticVerdict(rule))))];
    }

    internal IReadOnlyList<ItemVerdict> AutomaticVerdicts(AcceptanceRule rule)
    {
        return [.. items.Where(item => item.IsAcceptedBy(rule)).Select(item => item.AutomaticVerdict(rule))];
    }

    internal void RequirePending(ReviewItemKey key)
    {
        if (!Item(key).IsPending())
        {
            throw new ProposalChangedMeanwhileException();
        }
    }

    internal void AcceptAutomatically(ReviewItemKey key)
    {
        RequirePending(key);
        Item(key).AcceptAutomatically();
    }

    private static ProposalItemDecided AcceptedOnceRecorded(ReviewItem item, ProposalItemDecided recorded)
    {
        item.AcceptAutomatically();
        return recorded;
    }

    internal void RequireAutomaticallyAccepted(ReviewItemKey key)
    {
        Item(key).RequireAutomaticallyAccepted();
    }

    internal void CancelAutomaticAcceptance(ReviewItemKey key)
    {
        Item(key).CancelAutomaticAcceptance();
    }

    internal void Withdraw(ReviewItemKey key)
    {
        Item(key).Withdraw();
    }

    internal IReadOnlyList<ReviewItemKey> Withdrawn()
    {
        return [.. items.Where(item => item.IsWithdrawn()).Select(item => item.Key())];
    }

    internal IReadOnlyList<ReviewItemKey> Rejected()
    {
        return [.. items.Where(item => item.IsRejected()).Select(item => item.Key())];
    }

    internal bool AllAutomaticallyAccepted()
    {
        return items.Count > 0 && items.All(item => item.IsAutomaticallyAccepted());
    }

    internal IReadOnlyList<ReviewItemKey> Delivered()
    {
        return [.. items.Where(item => !item.IsRejected()).Select(item => item.Key())];
    }

    internal IReadOnlyList<DeliveredExample> DeliveredExamples(ApiIdentity api, ItemReviewers reviewers)
    {
        return [.. items.Where(item => !item.IsRejected()).Select(item => item.DeliveredExample(api, reviewers))];
    }

    internal IReadOnlyList<ReviewItemKey> Keys()
    {
        return [.. items.Select(item => item.Key())];
    }

    internal int PendingCount()
    {
        return items.Count(item => item.IsPending());
    }

    internal void DescribeTo(IProposalDescription description)
    {
        foreach (ReviewItem item in items)
        {
            item.DescribeTo(description);
        }

        description.Pending(PendingCount());
    }

    internal void RecordTo(IProposalRecording recording)
    {
        foreach (ReviewItem item in items)
        {
            item.RecordTo(recording);
        }
    }
}
