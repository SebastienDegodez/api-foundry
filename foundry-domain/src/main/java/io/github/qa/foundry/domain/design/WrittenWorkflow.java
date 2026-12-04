package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * One workflow of an existing Arazzo document: its id and its steps, in order.
 */
public record WrittenWorkflow(String workflowId, List<WrittenStep> steps) {
   public WrittenWorkflow {
      steps = List.copyOf(steps);
   }
}
