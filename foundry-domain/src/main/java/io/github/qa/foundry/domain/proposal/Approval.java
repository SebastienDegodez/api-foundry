package io.github.qa.foundry.domain.proposal;

import java.util.List;
import java.util.Optional;

/**
 * The approval of a proposal: what it would let out and, once approved, its
 * frozen snapshot (P-I2, P-I5, P-I6), without the examples of the rejected
 * items (E1.13).
 */
final class Approval {
   private DeliveryDraft draft;
   private ApprovedSnapshot snapshot;

   Approval(DeliveryCandidate candidate) {
      this.draft = new DeliveryDraft(candidate, Optional.empty());
   }

   /** Refused while a check of what it delivers failed (P-I5). */
   void approve(RejectionFilter filter, List<ReviewItemKey> rejected, CheckReport report) {
      report.requireDeliverable();
      snapshot = draft.snapshot(filter, rejected);
   }

   /** What would leave Foundry: the candidate without the rejected examples. */
   DeliveryCandidate candidate(RejectionFilter filter, List<ReviewItemKey> rejected) {
      return draft.delivering(filter, rejected);
   }

   /** Refused once approved: the snapshot holds the description (P-I6). */
   void edit(PullRequestText text) {
      if (isApproved()) {
         throw new PullRequestDescriptionFrozen();
      }
      draft = draft.describedAs(text);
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
      description.content(draft.candidate().proposed());
      description.approved(isApproved());
      draft.description().ifPresent(description::pullRequestText);
   }
}
