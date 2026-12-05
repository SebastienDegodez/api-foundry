package io.github.qa.foundry.domain.proposal;

import java.time.Instant;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.Optional;
import java.util.function.Consumer;

/**
 * Aggregate root of Proposal and decision (E1.5): the files a person decides
 * on, item by item, before anything leaves Foundry. Its state changes one
 * request at a time: a decision or an edit waits for an approval in progress,
 * then sees its outcome (P-I5, P-I6).
 */
public final class Proposal {
   private final ProposalIdentity identity;
   private final ReviewedContent reviewed;

   private Proposal(ProposalIdentity identity, ReviewedContent reviewed) {
      this.identity = identity;
      this.reviewed = reviewed;
   }

   /**
    * Creates a proposal from a submission: every item, keyed and with its
    * provenance, awaits a decision.
    */
   public static Proposal submit(ProposalId id, TeamSpaceId teamSpaceId, ProposedContent content,
         List<ReviewItem> items) {
      return submit(id, teamSpaceId, content, items, List.of());
   }

   /**
    * Creates a proposal from a submission with the notices of its producer, shown
    * to the reviewer (E1.2).
    */
   public static Proposal submit(ProposalId id, TeamSpaceId teamSpaceId, ProposedContent content,
         List<ReviewItem> items, List<Notice> notices) {
      return submit(id, teamSpaceId, content, items, notices, List.of());
   }

   /**
    * Creates a proposal from a submission whose producer also reports these notes
    * about the proposal as a whole (story #55).
    */
   public static Proposal submit(ProposalId id, TeamSpaceId teamSpaceId, ProposedContent content,
         List<ReviewItem> items, List<Notice> notices, List<ProposalNote> notes) {
      return submit(id, teamSpaceId, new ProposedDelivery(content, Optional.empty()), items, notices, notes);
   }

   /**
    * Creates a proposal from a submission that gives the contract its content is
    * designed from, for the checks of E1.10.
    */
   public static Proposal submit(ProposalId id, TeamSpaceId teamSpaceId, ProposedDelivery proposed,
         List<ReviewItem> items, List<Notice> notices, List<ProposalNote> notes) {
      return new Proposal(new ProposalIdentity(id, teamSpaceId),
            new ReviewedContent(new ReviewMaterial(new ReviewItems(items),
                  new ProducerReports(new ProposalNotes(notes), new Notices(notices))), new Approval(proposed)));
   }

   /**
    * Whether this is the proposal of that identifier in that team space (P-I4).
    */
   public boolean isIdentifiedBy(ProposalId id, TeamSpaceId teamSpaceId) {
      return identity.equals(new ProposalIdentity(id, teamSpaceId));
   }

   /** Whether this proposal belongs to that team space (P-I4). */
   public boolean belongsTo(TeamSpaceId teamSpaceId) {
      return identity.belongsTo(teamSpaceId);
   }

   /** Whether both are the same proposal, whatever their decisions. */
   public boolean sharesIdentityWith(Proposal other) {
      return identity.equals(other.identity);
   }

   /** How many items still await a decision. */
   public synchronized int pendingCount() {
      return reviewed.pendingCount();
   }

   /**
    * A person decides on one item: accepts or rejects it, with who decided, why
    * and when (E1.5, E1.13). Refused for an item the proposal does not hold
    * (P-I3), and once the proposal is approved (P-I2).
    *
    * @return the decision, as the journal keeps it (PRD §11 Audit)
    */
   public synchronized ProposalItemDecided decide(ReviewItemKey key, Ruling ruling) {
      reviewed.decide(key, ruling.verdict().decision().itemDecision());
      return new ProposalItemDecided(new DecidedItem(identity.id(), key), ruling);
   }

   /**
    * The explicit rule of the team accepts, without a person, every pending item
    * it accepts (E4.3, E1.13): each acceptance is stamped with the rule as its
    * author and that time. None once approved, nor unless the safeguards find the
    * proposal deliverable, read under the same lock as the acceptance. Each
    * acceptance is journaled before its item changes: an acceptance the journal
    * could not keep leaves its item, and the ones after it, pending.
    *
    * @return the acceptances, as the journal keeps them (PRD §11 Audit)
    */
   public synchronized List<ProposalItemDecided> acceptAutomatically(AcceptanceRule rule, Instant decidedAt,
         AcceptanceSafeguards safeguards) {
      DecisionStamp stamp = new DecisionStamp(Reviewer.TEAM_RULE, decidedAt);
      return reviewed.acceptAutomatically(rule, safeguards.deliverable(),
            verdict -> journaled(new ProposalItemDecided(new DecidedItem(identity.id(), verdict.key()),
                  new Ruling(verdict.verdict(), stamp)), safeguards.journal()));
   }

   private static ProposalItemDecided journaled(ProposalItemDecided decided, Consumer<ProposalItemDecided> journal) {
      journal.accept(decided);
      return decided;
   }

   /**
    * What keeps the pull request of this proposal from an automatic merge (E4.3,
    * E1.13): nothing once it is approved, holds items, every one accepted by the
    * team's rule (none decided by a person, none withdrawn), and its producer
    * noted nothing on it as a whole.
    */
   public synchronized Optional<MergeStopCause> automaticMergeHold() {
      return reviewed.automaticMergeHold();
   }

   /**
    * Journals, for every item, the automatic merge of the pull request delivering
    * it, or its giving up, in the name of the team's rule (E4.3, PRD §11 Audit);
    * changes no item.
    *
    * @return the entries, as the journal keeps them
    */
   public synchronized List<ProposalItemDecided> journalAutomaticMerge(Verdict verdict, Instant decidedAt,
         Consumer<ProposalItemDecided> journal) {
      Ruling ruling = new Ruling(verdict, new DecisionStamp(Reviewer.TEAM_RULE, decidedAt));
      return reviewed.keys().stream()
            .map(key -> journaled(new ProposalItemDecided(new DecidedItem(identity.id(), key), ruling), journal))
            .toList();
   }

   /**
    * Journals, for every item whose example the frozen snapshot holds (not
    * rejected, a withdrawn one included: P-I2), the opening by a person of the
    * pull request delivering it, with that ruling (E1.5, E1.13, PRD §11 Audit);
    * changes no item.
    *
    * @return the entries, as the journal keeps them
    */
   public synchronized List<ProposalItemDecided> journalPullRequest(Ruling ruling,
         Consumer<ProposalItemDecided> journal) {
      return reviewed.delivered().stream()
            .map(key -> journaled(new ProposalItemDecided(new DecidedItem(identity.id(), key), ruling), journal))
            .toList();
   }

   /**
    * A person cancels the automatic acceptance of one item (E4.3): before approval
    * the item awaits a person again; after it, the approved snapshot stays frozen
    * (P-I2), the item is withdrawn, once, and a withdrawal proposal of that
    * identifier holds the snapshot's files without the examples of every item
    * withdrawn so far, with no item to decide. Refused for an item the proposal
    * does not hold (P-I3), one the team's rule did not accept and one already
    * withdrawn. The cancellation is journaled before anything changes.
    *
    * @return the cancellation, as the journal keeps it, and the withdrawal, if any
    */
   public synchronized CancelledAcceptance cancelAutomaticAcceptance(ReviewItemKey key, DecisionStamp stamp,
         ProposalId withdrawalId, RejectionFilter filter, Consumer<ProposalItemDecided> journal) {
      Optional<Proposal> withdrawal = reviewed.withdrawalOf(key, filter)
            .map(delivery -> submit(withdrawalId, identity.teamSpaceId(), delivery, List.of(), List.of(),
                  List.of(new ProposalNote("AutomaticAcceptanceWithdrawn",
                        List.of(key.operation().value(), key.itemName().value(), identity.id().value())))));
      DecisionReason reason = new DecisionReason(withdrawal.map(proposal -> withdrawalId.value()).orElse(""));
      ProposalItemDecided decided = journaled(new ProposalItemDecided(new DecidedItem(identity.id(), key),
            new Ruling(Verdict.acceptanceCancelled(reason), stamp)), journal);
      reviewed.cancelAutomaticAcceptance(key);
      return new CancelledAcceptance(decided, withdrawal);
   }

   /**
    * A person corrects one value of an item (E5.1): the value changes in the
    * item's example, through the corrector, and in its provenance, and the item
    * awaits a decision again (P-I8). Refused for an item the proposal does not
    * hold (P-I3), a value the item does not trace, a value the schema of the
    * contract refuses at its path (E5.5), and once approved (P-I2).
    *
    * @return the correction, as the journal keeps it (PRD §11 Audit)
    */
   public synchronized ProposalItemDecided correct(ReviewItemKey key, Correction correction, DecisionStamp stamp,
         ExampleEditing editing) {
      Verdict corrected = reviewed.correct(key, correction, editing.conformance(),
            files -> editing.corrector().corrected(files, key, correction));
      return new ProposalItemDecided(new DecidedItem(identity.id(), key), new Ruling(corrected, stamp));
   }

   /**
    * What the schema of the contract says of a value a person is typing at a path
    * of an item's example (E5.5). Changes nothing. Refused for an item the
    * proposal does not hold (P-I3) and a value the item does not trace.
    */
   public synchronized ConformanceFindings judge(ReviewItemKey key, ValueEdit edit, ValueConformance conformance) {
      return reviewed.judge(key, edit, conformance);
   }

   /**
    * A person approves the whole proposal: refused while an item awaits a decision
    * (P-I1); then the checks run on what would leave (the files without the
    * examples of the rejected items, E1.13, and the pull request text: the edited
    * one, or Foundry's, written only when nobody edited it) and the approval
    * freezes exactly that, refused while a check failed (P-I5).
    */
   public synchronized void approve(RejectionFilter filter, PullRequestWriter writer, DeliveryChecks checks) {
      reviewed.approve(filter, () -> writer.write(this), checks);
   }

   /**
    * The snapshot a pull request leaves from (P-I7): the approved one, or, when
    * nobody approved yet, the one this approval freezes, with the same refusals as
    * {@link #approve} (P-I1, P-I5). Never approves twice.
    */
   public synchronized ApprovedSnapshot approvedForDelivery(RejectionFilter filter, PullRequestWriter writer,
         DeliveryChecks checks) {
      return reviewed.approvedForDelivery(filter, () -> writer.write(this), checks);
   }

   /**
    * What would leave Foundry now: what the checks of E1.10 read and the preview
    * shows.
    */
   public synchronized DeliveryCandidate deliveryCandidate(RejectionFilter filter, PullRequestWriter writer) {
      return reviewed.deliveryCandidate(filter, () -> writer.write(this));
   }

   /**
    * A person rewrites the title and body of the pull request before approval
    * (E1.10, P-I6).
    */
   public synchronized void editPullRequestDescription(PullRequestText text) {
      reviewed.editPullRequestDescription(text);
   }

   /** The approved snapshot, the only source of a download (P-I2). */
   public synchronized ApprovedSnapshot approvedSnapshot() {
      return reviewed.approvedSnapshot();
   }

   /**
    * The delivery that followed the decisions: the examples archive, once the
    * proposal is approved (E1.13).
    */
   public synchronized Optional<ArchiveName> delivery() {
      return reviewed.delivery();
   }

   /** Tells the proposal's identifier, content, notes, items and decisions. */
   public synchronized void describeTo(ProposalDescription description) {
      description.identifiedBy(identity.id());
      reviewed.describeTo(description);
   }

   /**
    * Tells everything this proposal holds, for a store to rebuild it with a
    * {@link ProposalRecall} (EP-008-S06).
    */
   public synchronized void recordTo(ProposalRecording recording) {
      recording.identity(identity.id(), identity.teamSpaceId());
      reviewed.recordTo(recording);
   }

   static Proposal recalled(ProposalIdentity identity, ReviewedContent reviewed) {
      return new Proposal(identity, reviewed);
   }
}
