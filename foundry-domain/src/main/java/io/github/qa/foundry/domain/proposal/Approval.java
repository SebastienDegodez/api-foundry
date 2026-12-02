package io.github.qa.foundry.domain.proposal;

import java.util.Optional;

/**
 * The approval of a proposal: what it would let out and, once approved, its
 * frozen snapshot (P-I2, P-I5, P-I6).
 */
final class Approval {
   private DeliveryDraft draft;
   private ApprovedSnapshot snapshot;

   Approval(DeliveryCandidate candidate) {
      this.draft = new DeliveryDraft(candidate, Optional.empty());
   }

   /** Refused while a check of the report failed (P-I5). */
   void approve(CheckReport report) {
      report.requireDeliverable();
      snapshot = draft.snapshot();
   }

   DeliveryCandidate candidate() {
      return draft.candidate();
   }

   /** Refused once approved: the snapshot holds the description (P-I6). */
   void edit(PullRequestText text) {
      if (snapshot != null) {
         throw new PullRequestDescriptionFrozen();
      }
      draft = draft.describedAs(text);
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
      description.approved(snapshot != null);
      draft.description().ifPresent(description::pullRequestText);
   }
}
