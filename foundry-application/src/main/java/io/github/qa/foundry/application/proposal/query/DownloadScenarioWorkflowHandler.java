package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflows;
import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflowsHandler;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.ScenarioWorkflowView;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;

/**
 * Handles {@link DownloadScenarioWorkflow} (E3.3, E1.10): the workflow of that
 * id is composed again from the same uploads; it leaves only when it is built
 * and its document is the one previewed (its SHA-256), else
 * {@link ScenarioWorkflowOutdated}, and only when it passes the checks of E1.10
 * ({@code DeliveryBlocked}). Nothing is written.
 */
public final class DownloadScenarioWorkflowHandler {
   private final ComposeScenarioWorkflowsHandler compose;
   private final DeliveryChecks checks;

   public DownloadScenarioWorkflowHandler(ComposeScenarioWorkflowsHandler compose, DeliveryChecks checks) {
      this.compose = compose;
      this.checks = checks;
   }

   public ScenarioWorkflowFile handle(DownloadScenarioWorkflow query) {
      ScenarioWorkflowView workflow = compose
            .handle(new ComposeScenarioWorkflows(query.teamSpaceId(), query.contract(), query.features())).workflows()
            .stream().filter(view -> view.workflowId().equals(query.workflowId())).filter(ScenarioWorkflowView::built)
            .filter(view -> ContractCorrections.digest(view.document()).equals(query.previewed())).findFirst()
            .orElseThrow(() -> new ScenarioWorkflowOutdated(query.workflowId()));
      WorkflowDelivery delivery = new WorkflowDelivery(workflow, query.contract());
      delivery.candidate().checkedWith(checks);
      return new ScenarioWorkflowFile(delivery.fileName(), workflow.document());
   }
}
