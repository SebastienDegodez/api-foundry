package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * A field (empty for the whole operation) a technique could not cover, and why:
 * where the gap is and what caused it.
 */
public record CoverageGap(GapLocation location, GapCause cause) {
   public CoverageGap(OperationKey operation, String field, ExampleLabel label, GapReason reason) {
      this(new GapLocation(operation, field), new GapCause(label, reason));
   }

   public OperationKey operation() {
      return location.operation();
   }

   /** The field's path, empty for the whole operation. */
   public String field() {
      return location.field();
   }

   public ExampleLabel label() {
      return cause.label();
   }

   public GapReason reason() {
      return cause.reason();
   }
}
