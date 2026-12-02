package io.github.qa.foundry.domain.proposal;

import java.util.List;
import java.util.Optional;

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

   void approve(RejectionFilter filter, List<ReviewItemKey> rejected) {
      snapshot = new ApprovedSnapshot(content.delivering(filter.withoutRejected(content.files(), rejected)));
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
      description.content(content);
      description.approved(snapshot != null);
   }
}
