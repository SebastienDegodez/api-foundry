package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;

/** The operations a session calls, in order, a repeated call one step. */
public record OperationSequence(List<OperationKey> operations) {
   public OperationSequence {
      operations = List.copyOf(operations);
   }

   public OperationKey first() {
      return operations.getFirst();
   }
}
