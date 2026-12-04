package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ComposeTrafficWorkflowsHandler;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;

/**
 * Handles {@link DownloadTrafficWorkflow} (E3.3, E1.10).
 */
public final class DownloadTrafficWorkflowHandler {
   public DownloadTrafficWorkflowHandler(ComposeTrafficWorkflowsHandler compose, DeliveryChecks checks) {
   }

   public ScenarioWorkflowFile handle(DownloadTrafficWorkflow query) {
      return new ScenarioWorkflowFile("", "");
   }
}
