package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ComposeTrafficWorkflows;
import io.github.qa.foundry.application.design.api.ComposeTrafficWorkflowsHandler;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.ScenarioWorkflowView;
import io.github.qa.foundry.application.design.api.TrafficWorkflows.TrafficWorkflowView;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;

/**
 * Handles {@link DownloadTrafficWorkflow} (E3.3, E1.10): the workflow of that
 * id is composed again from the same contract, traffic and correlation; it
 * leaves only when it is built and its document is the one previewed (its
 * SHA-256), else {@link ScenarioWorkflowOutdated}, and only when it passes the
 * checks of E1.10 ({@code DeliveryBlocked}). Nothing is written.
 */
public final class DownloadTrafficWorkflowHandler {
   private final ComposeTrafficWorkflowsHandler compose;
   private final DeliveryChecks checks;

   public DownloadTrafficWorkflowHandler(ComposeTrafficWorkflowsHandler compose, DeliveryChecks checks) {
      this.compose = compose;
      this.checks = checks;
   }

   public ScenarioWorkflowFile handle(DownloadTrafficWorkflow query) {
      ScenarioWorkflowView workflow = compose
            .handle(new ComposeTrafficWorkflows(query.teamSpaceId(), query.contract(), query.correlation())).workflows()
            .stream().map(TrafficWorkflowView::workflow).filter(view -> view.workflowId().equals(query.workflowId()))
            .filter(ScenarioWorkflowView::built)
            .filter(view -> ContractCorrections.digest(view.document()).equals(query.previewed())).findFirst()
            .orElseThrow(() -> new ScenarioWorkflowOutdated(query.workflowId()));
      WorkflowDelivery delivery = new WorkflowDelivery(workflow, query.contract());
      delivery.candidate().checkedWith(checks);
      return new ScenarioWorkflowFile(delivery.fileName(), workflow.document());
   }
}
