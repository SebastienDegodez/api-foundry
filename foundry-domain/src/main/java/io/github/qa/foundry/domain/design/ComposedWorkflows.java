package io.github.qa.foundry.domain.design;

import java.util.List;

/** The workflow of each scenario read, and what was not read. */
public record ComposedWorkflows(List<ScenarioWorkflow> workflows, WorkflowOmissions omissions) {
   public ComposedWorkflows {
      workflows = List.copyOf(workflows);
   }
}
