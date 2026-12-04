package io.github.qa.foundry.domain.design;

import java.util.List;

/** A workflow of an existing Arazzo and what each of its steps is given. */
public record CompletedWorkflow(String workflowId, List<CompletedStep> steps) {
   public CompletedWorkflow {
      steps = List.copyOf(steps);
   }
}
