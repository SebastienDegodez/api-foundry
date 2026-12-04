package io.github.qa.foundry.application.proposal.query;

/**
 * The scenario no longer gives the workflow the person previewed (its features,
 * the contract or the team's mappings changed, or it gives none): nothing is
 * delivered (E1.10), the person previews again.
 */
public final class ScenarioWorkflowOutdated extends RuntimeException {
   private final String scenario;

   public ScenarioWorkflowOutdated(String scenario) {
      super("The workflow of " + scenario + " changed since it was previewed");
      this.scenario = scenario;
   }

   public String scenario() {
      return scenario;
   }
}
