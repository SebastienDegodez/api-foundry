using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// An item of a proposal under human decision (E1.5): what was proposed, and its decision, pending until a person
/// decides.
/// </summary>
public sealed class ReviewItem
{
    private ProposedItem proposed;
    private Decision decision = Decision.Pending;

    private ReviewItem(ProposedItem proposed)
    {
        this.proposed = proposed;
    }

    public static ReviewItem Pending(ReviewItemKey key, Provenance provenance)
    {
        return Pending(key, provenance, Severity.Compatible);
    }

    public static ReviewItem Pending(ReviewItemKey key, Provenance provenance, Severity severity)
    {
        return new ReviewItem(new ProposedItem(key, new ProposedChange(provenance, severity)));
    }

    internal bool IsIdentifiedBy(ReviewItemKey key)
    {
        return proposed.IsIdentifiedBy(key);
    }

    internal bool SharesKeyWith(ReviewItem other)
    {
        return proposed.SharesKeyWith(other.proposed);
    }

    internal DuplicateReviewItemException DuplicateRefusal()
    {
        return new DuplicateReviewItemException(proposed.Key);
    }

    internal void Decide(Decision decided)
    {
        decision = decided;
    }

    internal DecisionReason ReasonFor(Correction correction)
    {
        return proposed.ReasonFor(correction);
    }

    internal void RequireTraced(CorrectedPath path)
    {
        proposed.RequireTraced(path);
    }

    internal void Correct(Correction correction)
    {
        proposed = proposed.Corrected(correction);
        decision = VerdictKind.Corrected.ItemDecision();
    }

    internal bool IsAcceptedBy(AcceptanceRule rule)
    {
        return IsPending() && rule.Accepts(proposed.Change.Provenance);
    }

    internal ItemVerdict AutomaticVerdict(AcceptanceRule rule)
    {
        return new ItemVerdict(Key(), Verdict.AutomaticallyAccepted(rule.ReasonFor(proposed.Change.Provenance)));
    }

    internal void AcceptAutomatically()
    {
        decision = VerdictKind.AutomaticallyAccepted.ItemDecision();
    }

    internal void RequireAutomaticallyAccepted()
    {
        if (decision != Decision.AutomaticallyAccepted)
        {
            throw new AutomaticAcceptanceNotFoundException(Key());
        }
    }

    internal void CancelAutomaticAcceptance()
    {
        RequireAutomaticallyAccepted();
        decision = VerdictKind.AcceptanceCancelled.ItemDecision();
    }

    internal void Withdraw()
    {
        RequireAutomaticallyAccepted();
        decision = Decision.Withdrawn;
    }

    internal bool IsWithdrawn()
    {
        return decision == Decision.Withdrawn;
    }

    internal bool IsAutomaticallyAccepted()
    {
        return decision == Decision.AutomaticallyAccepted;
    }

    internal bool IsRejected()
    {
        return decision == Decision.Rejected;
    }

    /// <summary>
    /// This item as a pull request delivers it (FR-104): reviewed by the person who accepted it, by the team's rule when
    /// the rule accepted it or a person withdrew that acceptance.
    /// </summary>
    internal DeliveredExample DeliveredExample(ApiIdentity api, ItemReviewers reviewers)
    {
        Reviewer reviewer = decision == Decision.Accepted ? reviewers.Of(Key()) : Reviewer.TeamRule;
        return new DeliveredExample(new ExampleSubject(api, Key()), new ExampleReview(proposed.Production(), reviewer));
    }

    internal ReviewItemKey Key()
    {
        return proposed.Key;
    }

    internal bool IsPending()
    {
        return decision == Decision.Pending;
    }

    internal void DescribeTo(IProposalDescription description)
    {
        proposed.DescribeTo(description, decision);
    }

    internal void RecordTo(IProposalRecording recording)
    {
        proposed.RecordTo(recording, decision);
    }

    internal static ReviewItem Recalled(ReviewItemKey key, ProposedChange change, Decision decision)
    {
        ReviewItem item = new(new ProposedItem(key, change));
        item.decision = decision;
        return item;
    }
}
