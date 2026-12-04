package io.github.qa.foundry.application.proposal.query;

/**
 * The scenarios no longer give the workflow of that id the person previewed
 * (its features, the contract or the team's mappings changed, or none gives
 * it): nothing is delivered (E1.10), the person previews again.
 */
public final class ScenarioWorkflowOutdated extends RuntimeException {
   private final String workflowId;

   public ScenarioWorkflowOutdated(String workflowId) {
      super("The workflow " + workflowId + " changed since it was previewed");
      this.workflowId = workflowId;
   }

   public String workflowId() {
      return workflowId;
   }
}
