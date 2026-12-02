package io.github.qa.foundry.domain.proposal;

/**
 * What a proposal delivers and, once approved, its frozen snapshot (P-I2).
 */
final class Delivery {
   private final ProposedContent content;
   private ApprovedSnapshot snapshot;

   Delivery(ProposedContent content) {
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
