package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ReviewItemKey;
import io.github.qa.foundry.domain.proposal.Severity;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;
import java.util.Optional;

/**
 * Read model of the preview of a delivery (E1.10): the files with their added
 * and removed lines and their diff, each change with its reason and the
 * versioned algorithm that produced it, and the checks.
 */
public record DeliveryPreview(ProposalId proposalId, ProposalSubject subject, List<FilePreview> files,
      List<Change> changes, DeliveryVerdict checks, boolean approved) {

   /** A file that would leave: its path, its line counts and its diff. */
   public record FilePreview(String path, int addedLines, int removedLines, List<DiffLine> diff) {
   }

   /** One line of a diff: added, removed or unchanged, and its text. */
   public record DiffLine(LineKind kind, String text) {
   }

   /** How a line of a diff changes. */
   public enum LineKind {
      ADDED, REMOVED, UNCHANGED
   }

   /**
    * A change: its item, its reason (the technique), the versioned algorithm that
    * produced it and its severity.
    */
   public record Change(ReviewItemKey item, String reason, Optional<AlgorithmRef> algorithm, Severity severity) {
   }
}
