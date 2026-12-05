package io.github.qa.foundry.domain.proposal;

import java.util.function.Supplier;
import java.util.function.UnaryOperator;
import java.util.List;
import java.util.Optional;

/**
 * The approval of a proposal: what it would let out and, once approved, the
 * snapshot of exactly what the checks read (P-I2, P-I5, P-I6), without the
 * examples of the rejected items (E1.13).
 */
final class Approval {
   private DeliveryDraft draft;
   private ApprovedSnapshot snapshot;

   Approval(ProposedDelivery proposed) {
      this.draft = new DeliveryDraft(proposed, Optional.empty());
   }

   /**
    * Runs the checks on the candidate and freezes that very candidate; refused
    * while a check failed (P-I5).
    */
   void approve(RejectionFilter filter, List<ReviewItemKey> rejected, Supplier<PullRequestText> generated,
         DeliveryChecks checks) {
      DeliveryCandidate candidate = draft.candidate(filter, rejected, generated);
      checks.check(candidate).requireDeliverable(candidate);
      snapshot = new ApprovedSnapshot(candidate.content());
   }

   /** What would leave now: what the preview shows and the checks read. */
   DeliveryCandidate candidate(RejectionFilter filter, List<ReviewItemKey> rejected,
         Supplier<PullRequestText> generated) {
      return draft.candidate(filter, rejected, generated);
   }

   /**
    * What the contract says of an edited value in the example of an item, read on
    * the draft's files and contract (E5.5).
    */
   ConformanceFindings judge(ReviewItemKey key, ValueEdit edit, ValueConformance conformance) {
      return conformance.judge(draft.proposed(), key, edit);
   }

   /** The files of the draft rewritten by a correction (P-I8). */
   void correct(UnaryOperator<ProposedFiles> rewrite) {
      draft = draft.corrected(rewrite);
   }

   /** Refused once approved: the snapshot holds the description (P-I6). */
   void edit(PullRequestText text) {
      if (isApproved()) {
         throw new PullRequestDescriptionFrozen();
      }
      draft = draft.describedAs(text);
   }

   /**
    * What withdrawing the examples of those items from the approved snapshot
    * delivers (E4.3): the snapshot's files without any of them, designed from the
    * same contract, nothing left to cover.
    */
   ProposedDelivery withdrawal(RejectionFilter filter, List<ReviewItemKey> withdrawn) {
      ProposedContent approved = approvedSnapshot().content().content();
      return new ProposedDelivery(new ProposedContent(approved.subject(),
            filter.withoutRejected(approved.files(), withdrawn), new CoverageReport(List.of())),
            draft.proposed().contract());
   }

   boolean isApproved() {
      return snapshot != null;
   }

   /** The examples archive once approved, the delivery of the proposal. */
   Optional<ArchiveName> delivery() {
      return Optional.ofNullable(snapshot).map(ApprovedSnapshot::archiveName);
   }

   /** The approved snapshot, the only source of a download (P-I2). */
   ApprovedSnapshot approvedSnapshot() {
      if (snapshot == null) {
         throw new ArchiveUnavailable();
      }
      return snapshot;
   }

   void describeTo(ProposalDescription description) {
      description.content(draft.proposed().proposed());
      draft.proposed().contract().ifPresent(description::contract);
      description.approved(isApproved());
      if (isApproved()) {
         description.approvedPullRequestText(snapshot.description());
         return;
      }
      draft.edited().ifPresent(description::pullRequestText);
   }

   void recordTo(ProposalRecording recording) {
      recording.delivery(draft.proposed());
      draft.edited().ifPresent(recording::edited);
      Optional.ofNullable(snapshot).map(ApprovedSnapshot::content).ifPresent(recording::approved);
   }

   /**
    * The approval as a store kept it: its draft, and its snapshot once approved.
    */
   static Approval recalled(DeliveryDraft draft, Optional<ApprovedSnapshot> snapshot) {
      Approval approval = new Approval(draft.proposed());
      approval.draft = draft;
      approval.snapshot = snapshot.orElse(null);
      return approval;
   }
}
