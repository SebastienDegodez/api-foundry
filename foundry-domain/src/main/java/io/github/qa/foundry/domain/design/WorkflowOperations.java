package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Optional;

/**
 * The operations of a contract a workflow step may call, in contract order.
 */
public record WorkflowOperations(List<WorkflowOperation> operations) {
   public WorkflowOperations {
      operations = List.copyOf(operations);
   }

   Optional<WorkflowOperation> find(OperationKey key) {
      return operations.stream().filter(operation -> operation.key().equals(key)).findFirst();
   }
}
