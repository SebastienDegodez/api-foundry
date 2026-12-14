using System.Runtime.CompilerServices;
using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// Aggregate root of Proposal and decision (E1.5): the files a person decides on, item by item, before anything
/// leaves Foundry. Its state changes one request at a time: a decision or an edit waits for an approval in progress,
/// then sees its outcome (P-I5, P-I6).
/// </summary>
public sealed class Proposal
{
    private readonly ProposalIdentity identity;
    private readonly ReviewedContent reviewed;

    private Proposal(ProposalIdentity identity, ReviewedContent reviewed)
    {
        this.identity = identity;
        this.reviewed = reviewed;
    }

    public static Proposal Submit(ProposalId id, TeamSpaceId teamSpaceId, ProposedContent content,
        IReadOnlyList<ReviewItem> items)
    {
        return Submit(id, teamSpaceId, content, items, []);
    }

    public static Proposal Submit(ProposalId id, TeamSpaceId teamSpaceId, ProposedContent content,
        IReadOnlyList<ReviewItem> items, IReadOnlyList<Notice> notices)
    {
        return Submit(id, teamSpaceId, content, items, notices, []);
    }

    public static Proposal Submit(ProposalId id, TeamSpaceId teamSpaceId, ProposedContent content,
        IReadOnlyList<ReviewItem> items, IReadOnlyList<Notice> notices, IReadOnlyList<ProposalNote> notes)
    {
        return Submit(id, teamSpaceId, new ProposedDelivery(content, null), items, notices, notes);
    }

    public static Proposal Submit(ProposalId id, TeamSpaceId teamSpaceId, ProposedDelivery proposed,
        IReadOnlyList<ReviewItem> items, IReadOnlyList<Notice> notices, IReadOnlyList<ProposalNote> notes)
    {
        return new Proposal(new ProposalIdentity(id, teamSpaceId),
            new ReviewedContent(new ReviewMaterial(new ReviewItems(items),
                new ProducerReports(new ProposalNotes(notes), new Notices(notices))), new Approval(proposed)));
    }

    public bool IsIdentifiedBy(ProposalId id, TeamSpaceId teamSpaceId)
    {
        return identity.Equals(new ProposalIdentity(id, teamSpaceId));
    }

    public bool BelongsTo(TeamSpaceId teamSpaceId)
    {
        return identity.BelongsTo(teamSpaceId);
    }

    public bool SharesIdentityWith(Proposal other)
    {
        return identity.Equals(other.identity);
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public int PendingCount()
    {
        return reviewed.PendingCount();
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public ProposalItemDecided Decide(ReviewItemKey key, Ruling ruling)
    {
        reviewed.Decide(key, ruling.Verdict.Decision.ItemDecision());
        return new ProposalItemDecided(new DecidedItem(identity.Id, key), ruling);
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public IReadOnlyList<ProposalItemDecided> AcceptAutomatically(AcceptanceRule rule, DateTimeOffset decidedAt,
        AcceptanceSafeguards safeguards)
    {
        DecisionStamp stamp = new(Reviewer.TeamRule, decidedAt);
        return reviewed.AcceptAutomatically(rule, safeguards.Deliverable,
            verdict => Journaled(new ProposalItemDecided(new DecidedItem(identity.Id, verdict.Key),
                new Ruling(verdict.Verdict, stamp)), safeguards.Journal));
    }

    /// <summary>Whether the proposal awaits its approval: the team's rule decides nothing once it is approved.</summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public bool AwaitsApproval()
    {
        return reviewed.AwaitsApproval();
    }

    /// <summary>
    /// The decisions the team's rule takes now, in the name of the rule, one per item it accepts, none once approved or
    /// when the checks of E1.10 found something (<paramref name="deliverable"/> false). Nothing changes: the caller
    /// journals each one, then keeps it with <see cref="KeepAutomaticAcceptance"/>.
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public IReadOnlyList<ProposalItemDecided> AutomaticAcceptances(AcceptanceRule rule, DateTimeOffset decidedAt, bool deliverable)
    {
        DecisionStamp stamp = new(Reviewer.TeamRule, decidedAt);
        return [.. reviewed.AutomaticVerdicts(rule, deliverable)
            .Select(verdict => new ProposalItemDecided(new DecidedItem(identity.Id, verdict.Key), new Ruling(verdict.Verdict, stamp)))];
    }

    /// <summary>
    /// Checks, without changing anything, that <see cref="KeepAutomaticAcceptance"/> would keep each of these acceptances,
    /// so the caller refuses before it journals a decision the proposal would then refuse to keep.
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public void RequireKeepable(IReadOnlyList<ProposalItemDecided> decisions)
    {
        foreach (ProposalItemDecided decided in decisions)
        {
            RequireAutomaticAcceptance(decided);
            reviewed.RequireAutomaticAcceptanceKeepable(decided.Item.Key);
        }
    }

    /// <summary>Keeps the acceptance of that item by the team's rule, once the caller journaled it.</summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public void KeepAutomaticAcceptance(ProposalItemDecided decided)
    {
        RequireAutomaticAcceptance(decided);
        reviewed.AcceptAutomatically(decided.Item.Key);
    }

    private void RequireAutomaticAcceptance(ProposalItemDecided decided)
    {
        RequireOwnDecision(decided.Item);
        if (decided.Ruling.Verdict.Decision != VerdictKind.AutomaticallyAccepted)
        {
            throw new ArgumentException("Only an automatic acceptance is kept as one.", nameof(decided));
        }
    }

    private void RequireOwnDecision(DecidedItem item)
    {
        if (item.ProposalId != identity.Id)
        {
            throw new ProposalNotFoundException(item.ProposalId);
        }
    }

    private static ProposalItemDecided Journaled(ProposalItemDecided decided, Action<ProposalItemDecided> journal)
    {
        journal(decided);
        return decided;
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public MergeStopCause? AutomaticMergeHold()
    {
        return reviewed.AutomaticMergeHold();
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public IReadOnlyList<ProposalItemDecided> JournalAutomaticMerge(Verdict verdict, DateTimeOffset decidedAt,
        Action<ProposalItemDecided> journal)
    {
        return [.. AutomaticMergeDecisions(verdict, decidedAt).Select(decided => Journaled(decided, journal))];
    }

    /// <summary>The decisions an automatic merge journals, one per item, in the name of the rule. Nothing is recorded here.</summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public IReadOnlyList<ProposalItemDecided> AutomaticMergeDecisions(Verdict verdict, DateTimeOffset decidedAt)
    {
        Ruling ruling = new(verdict, new DecisionStamp(Reviewer.TeamRule, decidedAt));
        return [.. reviewed.Keys().Select(key => new ProposalItemDecided(new DecidedItem(identity.Id, key), ruling))];
    }

    /// <summary>
    /// The decisions a pull request of this proposal journals, one per item it delivers, decided by <paramref name="ruling"/>.
    /// Nothing is recorded here: the caller journals them, outside the lock, once the pull request is open.
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public IReadOnlyList<ProposalItemDecided> JournalPullRequest(Ruling ruling)
    {
        return [.. reviewed.Delivered()
            .Select(key => new ProposalItemDecided(new DecidedItem(identity.Id, key), ruling))];
    }

    /// <summary>
    /// The examples a pull request of this proposal delivers, one per item it does not reject, each with the person who
    /// accepted it, or the team's rule when no person did (FR-104): the lines of the delivered examples journal.
    /// </summary>
    /// <remarks>Each example carries the status of its response the APIExamples files of the delivery give.</remarks>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public IReadOnlyList<ExamplePullRequestOpened> ExamplesOpened(PullRequestOpening opening, ItemReviewers reviewers, ExampleStatuses statuses)
    {
        return [.. reviewed.DeliveredExamples(reviewers).Select(example => new ExamplePullRequestOpened(statuses.Answered(example), opening))];
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public CancelledAcceptance CancelAutomaticAcceptance(ReviewItemKey key, DecisionStamp stamp,
        ProposalId withdrawalId, IRejectionFilter filter, Action<ProposalItemDecided> journal)
    {
        CancelledAcceptance cancelled = CancellationOf(key, stamp, withdrawalId, filter);
        journal(cancelled.Decided);
        reviewed.CancelAutomaticAcceptance(key);
        return cancelled;
    }

    /// <summary>
    /// What cancelling the automatic acceptance of that item decides: the decision to journal and, when the proposal was
    /// approved, the withdrawal proposal. Nothing changes: the caller journals the decision, then keeps the cancellation
    /// with <see cref="CancelAutomaticAcceptance(CancelledAcceptance)"/>. An item not accepted automatically is refused.
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public CancelledAcceptance CancellationOf(ReviewItemKey key, DecisionStamp stamp,
        ProposalId withdrawalId, IRejectionFilter filter)
    {
        Proposal? withdrawal = reviewed.WithdrawalOf(key, filter) is { } delivery
            ? Submit(withdrawalId, identity.TeamSpaceId, delivery, [], [],
                [new ProposalNote("AutomaticAcceptanceWithdrawn",
                    new[] { key.Operation.Value, key.ItemName.Value, identity.Id.Value }.ToValueList())])
            : null;
        DecisionReason reason = new(withdrawal is null ? "" : withdrawalId.Value);
        return new CancelledAcceptance(new ProposalItemDecided(new DecidedItem(identity.Id, key),
            new Ruling(Verdict.AcceptanceCancelled(reason), stamp)), withdrawal);
    }

    /// <summary>
    /// Checks, without changing anything, that <see cref="CancelAutomaticAcceptance(CancelledAcceptance)"/> would keep that
    /// cancellation, so the caller refuses before it writes anything.
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public void RequireCancellable(CancelledAcceptance cancelled)
    {
        RequireOwnDecision(cancelled.Decided.Item);
        reviewed.RequireCancellable(cancelled.Decided.Item.Key, cancelled.Withdrawal is not null);
    }

    /// <summary>
    /// Keeps the cancellation that <see cref="CancellationOf"/> decided, once the caller journaled it: the item is
    /// withdrawn when the decision carries a withdrawal proposal, cancelled otherwise. A proposal whose approval is no
    /// longer what was decided is refused with <see cref="ProposalChangedMeanwhileException"/>.
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public void CancelAutomaticAcceptance(CancelledAcceptance cancelled)
    {
        RequireOwnDecision(cancelled.Decided.Item);
        reviewed.CancelAutomaticAcceptance(cancelled.Decided.Item.Key, cancelled.Withdrawal is not null);
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public ItemCorrected Correct(ReviewItemKey key, Correction correction, DecisionStamp stamp,
        ExampleEditing editing)
    {
        Verdict corrected = reviewed.Correct(key, correction, editing.Conformance,
            files => editing.Corrector.Corrected(files, key, correction));
        return new ItemCorrected(new ProposalItemDecided(new DecidedItem(identity.Id, key), new Ruling(corrected, stamp)), correction);
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public ConformanceFindings Judge(ReviewItemKey key, ValueEdit edit, IValueConformance conformance)
    {
        return reviewed.Judge(key, edit, conformance);
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public void Approve(IRejectionFilter filter, IPullRequestWriter writer, IDeliveryChecks checks)
    {
        reviewed.Approve(filter, () => writer.Write(this), checks);
    }

    /// <summary>
    /// The candidate an approval would freeze, refused while an item awaits a decision (P-I1). A caller reads its checks
    /// and hands that very instance back with the report to <see cref="Approve(DeliveryCandidate, CheckReport)"/> (P-I5).
    /// </summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public DeliveryCandidate ApprovalCandidate(IRejectionFilter filter, IPullRequestWriter writer)
    {
        return reviewed.ApprovalCandidate(filter, () => writer.Write(this));
    }

    /// <summary>Approves, freezing exactly the candidate the report was made from (P-I5).</summary>
    [MethodImpl(MethodImplOptions.Synchronized)]
    public void Approve(DeliveryCandidate candidate, CheckReport report)
    {
        reviewed.Approve(candidate, report);
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public bool IsApproved()
    {
        return reviewed.IsApproved();
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public ApprovedSnapshot ApprovedForDelivery(IRejectionFilter filter, IPullRequestWriter writer,
        IDeliveryChecks checks)
    {
        return reviewed.ApprovedForDelivery(filter, () => writer.Write(this), checks);
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public DeliveryCandidate DeliveryCandidate(IRejectionFilter filter, IPullRequestWriter writer)
    {
        return reviewed.DeliveryCandidate(filter, () => writer.Write(this));
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public void EditPullRequestDescription(PullRequestText text)
    {
        reviewed.EditPullRequestDescription(text);
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public ApprovedSnapshot ApprovedSnapshot()
    {
        return reviewed.ApprovedSnapshot();
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public ArchiveName? Delivery()
    {
        return reviewed.Delivery();
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public void DescribeTo(IProposalDescription description)
    {
        description.IdentifiedBy(identity.Id);
        reviewed.DescribeTo(description);
    }

    [MethodImpl(MethodImplOptions.Synchronized)]
    public void RecordTo(IProposalRecording recording)
    {
        recording.Identity(identity.Id, identity.TeamSpaceId);
        reviewed.RecordTo(recording);
    }

    internal static Proposal Recalled(ProposalIdentity identity, ReviewedContent reviewed)
    {
        return new Proposal(identity, reviewed);
    }
}
