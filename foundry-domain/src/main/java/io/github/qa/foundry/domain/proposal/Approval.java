package io.github.qa.foundry.domain.proposal;

/**
 * The approval of a proposal: the content to approve and, once approved, its
 * frozen snapshot (P-I2).
 */
final class Approval {
   private final ProposedContent content;
   private ApprovedSnapshot snapshot;

   Approval(ProposedContent content) {
      this.content = content;
   }

   void approve() {
      snapshot = new ApprovedSnapshot(content);
   }

   /** The approved snapshot, the only source of a download (P-I2). */
   ApprovedSnapshot approvedSnapshot() {
      if (snapshot == null) {
         throw new ArchiveUnavailable();
      }
      return snapshot;
   }

   void describeTo(ProposalDescription description) {
      description.content(content);
      description.approved(snapshot != null);
   }
}
