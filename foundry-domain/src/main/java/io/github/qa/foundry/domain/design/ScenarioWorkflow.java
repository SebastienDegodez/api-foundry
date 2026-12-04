package io.github.qa.foundry.domain.design;

/** The workflow of one scenario: its heading and its steps. */
public record ScenarioWorkflow(WorkflowHeading heading, WorkflowSteps steps) {
   public boolean built() {
      return steps.built();
   }
}
