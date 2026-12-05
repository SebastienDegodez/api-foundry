package io.github.qa.foundry.domain.proposal;

import java.util.List;
import java.util.Optional;
import java.util.function.Function;

/**
 * What a person reviews before approving: the items to decide on and what the
 * producer reports alongside them, its notes and notices, which take no
 * decision.
 */
final class ReviewMaterial {
   private final ReviewItems items;
   private final ProducerReports reports;

   ReviewMaterial(ReviewItems items, ProducerReports reports) {
      this.items = items;
      this.reports = reports;
   }

   void decide(ReviewItemKey key, Decision decision) {
      items.decide(key, decision);
   }

   /**
    * The reason a correction of that item would journal; refused when untraced.
    */
   DecisionReason reasonFor(ReviewItemKey key, Correction correction) {
      return items.reasonFor(key, correction);
   }

   void requireTraced(ReviewItemKey key, CorrectedPath path) {
      items.requireTraced(key, path);
   }

   void correct(ReviewItemKey key, Correction correction) {
      items.correct(key, correction);
   }

   List<ProposalItemDecided> acceptAutomatically(AcceptanceRule rule,
         Function<ItemVerdict, ProposalItemDecided> record) {
      return items.acceptAutomatically(rule, record);
   }

   void requireAutomaticallyAccepted(ReviewItemKey key) {
      items.requireAutomaticallyAccepted(key);
   }

   void cancelAutomaticAcceptance(ReviewItemKey key) {
      items.cancelAutomaticAcceptance(key);
   }

   void withdraw(ReviewItemKey key) {
      items.withdraw(key);
   }

   List<ReviewItemKey> withdrawn() {
      return items.withdrawn();
   }

   /**
    * An item the team's rule did not accept, or none at all, then a note of the
    * producer on the proposal as a whole keep it from an automatic merge (E4.3).
    */
   Optional<MergeStopCause> automaticMergeHold() {
      if (!items.allAutomaticallyAccepted()) {
         return Optional.of(MergeStopCause.NOT_ACCEPTED_BY_RULE);
      }
      return reports.automaticMergeHold();
   }

   List<ReviewItemKey> keys() {
      return items.keys();
   }

   List<ReviewItemKey> delivered() {
      return items.delivered();
   }

   List<ReviewItemKey> rejected() {
      return items.rejected();
   }

   int pendingCount() {
      return items.pendingCount();
   }

   void describeTo(ProposalDescription description) {
      reports.describeNotesTo(description);
      items.describeTo(description);
      reports.describeNoticesTo(description);
   }

   void recordTo(ProposalRecording recording) {
      items.recordTo(recording);
      reports.recordTo(recording);
   }
}
