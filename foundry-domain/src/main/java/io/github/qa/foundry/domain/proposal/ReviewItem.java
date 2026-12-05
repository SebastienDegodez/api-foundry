package io.github.qa.foundry.domain.proposal;

/**
 * An item of a proposal under human decision (E1.5): what was proposed, and its
 * decision, pending until a person decides.
 */
public final class ReviewItem {
   private ProposedItem proposed;
   private Decision decision = Decision.PENDING;

   private ReviewItem(ProposedItem proposed) {
      this.proposed = proposed;
   }

   /** A submitted item, awaiting a decision. */
   public static ReviewItem pending(ReviewItemKey key, Provenance provenance) {
      return pending(key, provenance, Severity.COMPATIBLE);
   }

   /** A submitted change of that severity, awaiting a decision (E1.20). */
   public static ReviewItem pending(ReviewItemKey key, Provenance provenance, Severity severity) {
      return new ReviewItem(new ProposedItem(key, new ProposedChange(provenance, severity)));
   }

   boolean isIdentifiedBy(ReviewItemKey key) {
      return proposed.isIdentifiedBy(key);
   }

   boolean sharesKeyWith(ReviewItem other) {
      return proposed.sharesKeyWith(other.proposed);
   }

   DuplicateReviewItem duplicateRefusal() {
      return new DuplicateReviewItem(proposed.key());
   }

   void decide(Decision decision) {
      this.decision = decision;
   }

   /**
    * The reason the journal keeps for a correction of the item (E5.1); refused
    * when the item does not trace that value.
    */
   DecisionReason reasonFor(Correction correction) {
      return proposed.reasonFor(correction);
   }

   void requireTraced(CorrectedPath path) {
      proposed.requireTraced(path);
   }

   /**
    * A person corrects one value of the item: the item awaits a decision again
    * (P-I8, E5.1).
    */
   void correct(Correction correction) {
      proposed = proposed.corrected(correction);
      decision = VerdictKind.CORRECTED.itemDecision();
   }

   /** Whether it awaits a decision the team's rule takes on its own (E4.3). */
   boolean isAcceptedBy(AcceptanceRule rule) {
      return isPending() && rule.accepts(proposed.change().provenance());
   }

   /**
    * What the team's rule decides on the item, keeping the score it reached and
    * the threshold (E4.3); changes nothing.
    */
   ItemVerdict automaticVerdict(AcceptanceRule rule) {
      return new ItemVerdict(key(), Verdict.automaticallyAccepted(rule.reasonFor(proposed.change().provenance())));
   }

   /** The team's rule accepted the item, once the journal kept it (E4.3). */
   void acceptAutomatically() {
      decision = VerdictKind.AUTOMATICALLY_ACCEPTED.itemDecision();
   }

   /**
    * Refused with {@link AutomaticAcceptanceNotFound} unless the team's rule
    * accepted the item.
    */
   void requireAutomaticallyAccepted() {
      if (decision != Decision.AUTOMATICALLY_ACCEPTED) {
         throw new AutomaticAcceptanceNotFound(key());
      }
   }

   /** A person cancels its automatic acceptance: it awaits a person (E4.3). */
   void cancelAutomaticAcceptance() {
      requireAutomaticallyAccepted();
      decision = VerdictKind.ACCEPTANCE_CANCELLED.itemDecision();
   }

   /**
    * A person cancels its automatic acceptance after approval: its example is
    * withdrawn, once (E4.3).
    */
   void withdraw() {
      requireAutomaticallyAccepted();
      decision = Decision.WITHDRAWN;
   }

   boolean isWithdrawn() {
      return decision == Decision.WITHDRAWN;
   }

   boolean isAutomaticallyAccepted() {
      return decision == Decision.AUTOMATICALLY_ACCEPTED;
   }

   boolean isRejected() {
      return decision == Decision.REJECTED;
   }

   ReviewItemKey key() {
      return proposed.key();
   }

   boolean isPending() {
      return decision == Decision.PENDING;
   }

   void describeTo(ProposalDescription description) {
      proposed.describeTo(description, decision);
   }

   void recordTo(ProposalRecording recording) {
      proposed.recordTo(recording, decision);
   }

   /** The item as a store kept it, with its decision. */
   static ReviewItem recalled(ReviewItemKey key, ProposedChange change, Decision decision) {
      ReviewItem item = new ReviewItem(new ProposedItem(key, change));
      item.decision = decision;
      return item;
   }
}
