package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The workflows of an existing Arazzo completed with examples (E3.8), and the
 * new examples designed for them, to propose for review.
 */
public record CompletedWorkflows(List<CompletedWorkflow> workflows, ExampleSet designed) {
   public CompletedWorkflows {
      workflows = List.copyOf(workflows);
   }
}
