package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ComposeTrafficWorkflowsHandler;
import io.github.qa.foundry.application.design.api.TrafficWorkflows;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import java.util.List;

/**
 * Handles {@link PreviewTrafficWorkflows} (E3.1, E3.3, E1.10).
 */
public final class PreviewTrafficWorkflowsHandler {
   public PreviewTrafficWorkflowsHandler(ComposeTrafficWorkflowsHandler compose, DeliveryChecks checks) {
   }

   public TrafficWorkflowsPreview handle(PreviewTrafficWorkflows query) {
      return new TrafficWorkflowsPreview(new TrafficWorkflows(List.of(), List.of()), List.of());
   }
}
