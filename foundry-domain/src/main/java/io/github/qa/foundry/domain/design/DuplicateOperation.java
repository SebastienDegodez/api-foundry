package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;

/** Refusal of a contract that declares the same operation key twice. */
public final class DuplicateOperation extends RuntimeException {
   private final OperationKey operation;

   public DuplicateOperation(OperationKey operation) {
      super("DuplicateOperation");
      this.operation = operation;
   }

   public OperationKey operation() {
      return operation;
   }
}
