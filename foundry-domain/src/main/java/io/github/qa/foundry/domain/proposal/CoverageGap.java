package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * What the submitting context could not cover: where, the operation and the
 * field (empty for the whole operation), and why, the technique and algorithm
 * that tried and the reason.
 */
public record CoverageGap(GapLocation location, GapCause cause) {
   public CoverageGap(OperationKey operation, String field, Provenance provenance, String reason) {
      this(new GapLocation(operation, field), new GapCause(provenance, reason));
   }

   public OperationKey operation() {
      return location.operation();
   }

   /** The field's path, empty for the whole operation. */
   public String field() {
      return location.field();
   }

   /** The technique and algorithm that tried. */
   public Provenance provenance() {
      return cause.provenance();
   }

   /** The reason code. */
   public String reason() {
      return cause.reason();
   }
}
