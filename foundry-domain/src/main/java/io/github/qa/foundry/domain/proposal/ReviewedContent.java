package io.github.qa.foundry.domain.proposal;

import java.util.function.BooleanSupplier;
import java.util.function.Function;
import java.util.function.Supplier;
import java.util.function.UnaryOperator;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * The content of a proposal under review: what a person reviews, its items, the
 * notes and notices of its producer, and its approval once every item is
 * decided (P-I1, P-I2).
 */
final class ReviewedContent {
   private final ReviewMaterial material;
   private final Approval approval;

   ReviewedContent(ReviewMaterial material, Approval approval) {
      this.material = material;
      this.approval = approval;
   }

   int pendingCount() {
      return material.pendingCount();
   }

   void decide(ReviewItemKey key, Decision decision) {
      if (approval.isApproved()) {
         throw new ProposalAlreadyApproved();
      }
      material.decide(key, decision);
   }

   /**
    * A person corrects one value of an item, in the item and in its example
    * (P-I8); refused once approved (P-I2). All or nothing: the item is checked and
    * its example rewritten before anything changes, so a refusal leaves the
    * proposal as it was.
    */
   Verdict correct(ReviewItemKey key, Correction correction, ValueConformance conformance,
         UnaryOperator<ProposedFiles> rewrite) {
      if (approval.isApproved()) {
         throw new ProposalAlreadyApproved();
      }
      DecisionReason reason = material.reasonFor(key, correction);
      approval.judge(key, correction.edit(), conformance).requireConforming(correction.path());
      approval.correct(rewrite);
      material.correct(key, correction);
      return Verdict.corrected(reason);
   }

   /**
    * What the contract says of a value typed at a path the item traces (E5.5);
    * changes nothing.
    */
   ConformanceFindings judge(ReviewItemKey key, ValueEdit edit, ValueConformance conformance) {
      material.requireTraced(key, edit.path());
      return approval.judge(key, edit, conformance);
   }

   /**
    * The team's rule accepts the pending items it accepts; none once approved, the
    * decisions being over (P-I2, E4.3), nor while the checks find anything on what
    * the proposal would let out (E1.10).
    */
   List<ProposalItemDecided> acceptAutomatically(AcceptanceRule rule, BooleanSupplier deliverable,
         Function<ItemVerdict, ProposalItemDecided> record) {
      if (approval.isApproved() || !deliverable.getAsBoolean()) {
         return List.of();
      }
      return material.acceptAutomatically(rule, record);
   }

   /**
    * What cancelling the automatic acceptance of an item would deliver; changes
    * nothing. Before approval nothing: the item awaits a person again. After it,
    * the frozen snapshot stays as it is (P-I2) and a withdrawal delivers the
    * snapshot without the examples of every item withdrawn so far and of this one
    * (E4.3). Refused unless the team's rule accepted the item.
    */
   Optional<ProposedDelivery> withdrawalOf(ReviewItemKey key, RejectionFilter filter) {
      material.requireAutomaticallyAccepted(key);
      if (!approval.isApproved()) {
         return Optional.empty();
      }
      return Optional
            .of(approval.withdrawal(filter, Stream.concat(material.withdrawn().stream(), Stream.of(key)).toList()));
   }

   /**
    * A person cancels the automatic acceptance of an item: before approval it
    * awaits a person again; after it, the item is withdrawn, once (E4.3).
    */
   void cancelAutomaticAcceptance(ReviewItemKey key) {
      if (approval.isApproved()) {
         material.withdraw(key);
         return;
      }
      material.cancelAutomaticAcceptance(key);
   }

   /**
    * What keeps the proposal from an automatic merge: not approved yet, or what
    * its material holds (E4.3).
    */
   Optional<MergeStopCause> automaticMergeHold() {
      if (!approval.isApproved()) {
         return Optional.of(MergeStopCause.NOT_APPROVED);
      }
      return material.automaticMergeHold();
   }

   List<ReviewItemKey> keys() {
      return material.keys();
   }

   List<ReviewItemKey> delivered() {
      return material.delivered();
   }

   void approve(RejectionFilter filter, Supplier<PullRequestText> generated, DeliveryChecks checks) {
      int pending = material.pendingCount();
      if (pending > 0) {
         throw new ApprovalRefused(pending);
      }
      approval.approve(filter, material.rejected(), generated, checks);
   }

   ApprovedSnapshot approvedForDelivery(RejectionFilter filter, Supplier<PullRequestText> generated,
         DeliveryChecks checks) {
      if (!approval.isApproved()) {
         approve(filter, generated, checks);
      }
      return approval.approvedSnapshot();
   }

   DeliveryCandidate deliveryCandidate(RejectionFilter filter, Supplier<PullRequestText> generated) {
      return approval.candidate(filter, material.rejected(), generated);
   }

   void editPullRequestDescription(PullRequestText text) {
      approval.edit(text);
   }

   Optional<ArchiveName> delivery() {
      return approval.delivery();
   }

   ApprovedSnapshot approvedSnapshot() {
      return approval.approvedSnapshot();
   }

   void describeTo(ProposalDescription description) {
      approval.describeTo(description);
      material.describeTo(description);
   }

   void recordTo(ProposalRecording recording) {
      approval.recordTo(recording);
      material.recordTo(recording);
   }
}
