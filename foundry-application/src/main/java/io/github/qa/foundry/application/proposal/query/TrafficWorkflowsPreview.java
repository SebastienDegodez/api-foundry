package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.TrafficWorkflows;
import io.github.qa.foundry.application.proposal.query.ScenarioWorkflowsPreview.WorkflowDeliveryView;
import java.util.List;

/**
 * Read Model: the workflows of the journeys the traffic correlates and, for
 * each built one, its file, the SHA-256 of its document and the verdict of the
 * checks of E1.10 (E3.1, E3.3).
 */
public record TrafficWorkflowsPreview(TrafficWorkflows workflows, List<WorkflowDeliveryView> deliveries) {
   public TrafficWorkflowsPreview {
      deliveries = List.copyOf(deliveries);
   }
}
