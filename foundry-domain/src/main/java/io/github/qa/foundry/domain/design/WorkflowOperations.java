package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The operations of a contract a workflow step may call, in contract order.
 */
public record WorkflowOperations(List<WorkflowOperation> operations) {
   public WorkflowOperations {
      operations = List.copyOf(operations);
   }
}
