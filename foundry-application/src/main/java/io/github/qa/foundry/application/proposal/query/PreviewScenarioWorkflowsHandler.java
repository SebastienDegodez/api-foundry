package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflows;
import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflowsHandler;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.ScenarioWorkflowView;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.application.proposal.query.ScenarioWorkflowsPreview.WorkflowDeliveryView;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;

/**
 * Handles {@link PreviewScenarioWorkflows} (E3.3, E1.10): the workflows Test
 * design composes and, for each built one, its file, the SHA-256 of its
 * document and the verdict of the checks of E1.10 on it, as before any
 * delivery. Nothing is kept: the download composes again from the same uploads
 * and compares the digest.
 */
public final class PreviewScenarioWorkflowsHandler {
   private final ComposeScenarioWorkflowsHandler compose;
   private final DeliveryChecks checks;

   public PreviewScenarioWorkflowsHandler(ComposeScenarioWorkflowsHandler compose, DeliveryChecks checks) {
      this.compose = compose;
      this.checks = checks;
   }

   public ScenarioWorkflowsPreview handle(PreviewScenarioWorkflows query) {
      ScenarioWorkflows workflows = compose
            .handle(new ComposeScenarioWorkflows(query.teamSpaceId(), query.contract(), query.features()));
      return new ScenarioWorkflowsPreview(workflows, workflows.workflows().stream().filter(ScenarioWorkflowView::built)
            .map(workflow -> delivery(workflow, query)).toList());
   }

   private WorkflowDeliveryView delivery(ScenarioWorkflowView workflow, PreviewScenarioWorkflows query) {
      return new WorkflowDeliveryView(workflow.scenario(), workflow.workflowId(), workflow.file(),
            ContractCorrections.digest(workflow.document()),
            DeliveryVerdict.of(checks.check(new WorkflowDelivery(workflow, query.contract()).candidate())));
   }
}
