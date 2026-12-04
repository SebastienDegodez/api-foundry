package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ScenarioWorkflows;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import java.util.List;

/**
 * Read Model: the workflows of the scenarios and, for each built one, its file,
 * the SHA-256 of its document (what the download must still hold) and the
 * verdict of the checks of E1.10 (E3.3), and the addition of {@code links}
 * proposed to the contract for the links deduced from traffic (E3.7).
 */
public record ScenarioWorkflowsPreview(ScenarioWorkflows workflows, List<WorkflowDeliveryView> deliveries,
      ContractLinksPreview links) {
   public ScenarioWorkflowsPreview {
      deliveries = List.copyOf(deliveries);
   }

   /**
    * The delivery of one built workflow, by its id (unique in the request) and its
    * scenario's reference.
    */
   public record WorkflowDeliveryView(String scenario, String workflowId, String file, String digest,
         DeliveryVerdict checks) {
   }
}
