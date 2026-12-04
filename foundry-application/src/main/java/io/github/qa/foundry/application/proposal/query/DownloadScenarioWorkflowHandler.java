package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflowsHandler;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;

/**
 * Handles {@link DownloadScenarioWorkflow} (E3.3, E1.10).
 */
public final class DownloadScenarioWorkflowHandler {
   private final ComposeScenarioWorkflowsHandler compose;
   private final DeliveryChecks checks;

   public DownloadScenarioWorkflowHandler(ComposeScenarioWorkflowsHandler compose, DeliveryChecks checks) {
      this.compose = compose;
      this.checks = checks;
   }

   public ScenarioWorkflowFile handle(DownloadScenarioWorkflow query) {
      return new ScenarioWorkflowFile("", "");
   }
}
