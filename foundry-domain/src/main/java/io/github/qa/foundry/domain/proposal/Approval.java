package io.github.qa.foundry.domain.proposal;

/**
 * The approval of a proposal: the content to approve and, once approved, its
 * frozen snapshot (P-I2).
 */
final class Approval {
   private final DeliveryCandidate candidate;
   private ApprovedSnapshot snapshot;

   Approval(DeliveryCandidate candidate) {
      this.candidate = candidate;
   }

   void approve(CheckReport report) {
      snapshot = new ApprovedSnapshot(candidate.proposed());
   }

   DeliveryCandidate candidate() {
      return candidate;
   }

   void edit(PullRequestText text) {
      // Skeleton: the edited description is not kept yet.
   }

   /** The approved snapshot, the only source of a download (P-I2). */
   ApprovedSnapshot approvedSnapshot() {
      if (snapshot == null) {
         throw new ArchiveUnavailable();
      }
      return snapshot;
   }

   void describeTo(ProposalDescription description) {
      description.content(candidate.proposed());
      description.approved(snapshot != null);
   }
}
