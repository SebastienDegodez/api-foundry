package io.github.qa.foundry.domain.proposal;

import java.util.function.Supplier;
import java.util.function.UnaryOperator;
import java.util.Optional;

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
}
