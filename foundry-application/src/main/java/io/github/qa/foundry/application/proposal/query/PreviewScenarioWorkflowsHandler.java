package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflowsHandler;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import java.util.List;

/**
 * Handles {@link PreviewScenarioWorkflows} (E3.3, E1.10).
 */
public final class PreviewScenarioWorkflowsHandler {
   private final ComposeScenarioWorkflowsHandler compose;
   private final DeliveryChecks checks;

   public PreviewScenarioWorkflowsHandler(ComposeScenarioWorkflowsHandler compose, DeliveryChecks checks) {
      this.compose = compose;
      this.checks = checks;
   }

   public ScenarioWorkflowsPreview handle(PreviewScenarioWorkflows query) {
      return new ScenarioWorkflowsPreview(new ScenarioWorkflows(List.of(), List.of()), List.of());
   }
}
