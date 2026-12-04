package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ComposeTrafficWorkflows;
import io.github.qa.foundry.application.design.api.ComposeTrafficWorkflowsHandler;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.ScenarioWorkflowView;
import io.github.qa.foundry.application.design.api.TrafficWorkflows;
import io.github.qa.foundry.application.design.api.TrafficWorkflows.TrafficWorkflowView;
import io.github.qa.foundry.application.proposal.query.ScenarioWorkflowsPreview.WorkflowDeliveryView;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.domain.proposal.CheckReport;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import java.util.List;
import java.util.stream.IntStream;

/**
 * Handles {@link PreviewTrafficWorkflows} (E3.1, E3.3, E1.10): the workflows
 * Test design composes from the journeys the traffic correlates and, for each
 * built one, its file, the SHA-256 of its document and the verdict of the
 * checks of E1.10 on it, as for a scenario's workflow, checked together so that
 * the contract is read once. Nothing is kept: the download composes again and
 * compares the digest.
 */
public final class PreviewTrafficWorkflowsHandler {
   private final ComposeTrafficWorkflowsHandler compose;
   private final DeliveryChecks checks;

   public PreviewTrafficWorkflowsHandler(ComposeTrafficWorkflowsHandler compose, DeliveryChecks checks) {
      this.compose = compose;
      this.checks = checks;
   }

   public TrafficWorkflowsPreview handle(PreviewTrafficWorkflows query) {
      TrafficWorkflows workflows = compose
            .handle(new ComposeTrafficWorkflows(query.teamSpaceId(), query.contract(), query.correlation()));
      List<ScenarioWorkflowView> built = workflows.workflows().stream().map(TrafficWorkflowView::workflow)
            .filter(ScenarioWorkflowView::built).toList();
      List<CheckReport> reports = checks.checkEach(
            built.stream().map(workflow -> new WorkflowDelivery(workflow, query.contract()).candidate()).toList());
      return new TrafficWorkflowsPreview(workflows, IntStream.range(0, built.size())
            .mapToObj(index -> delivery(built.get(index), reports.get(index))).toList());
   }

   private static WorkflowDeliveryView delivery(ScenarioWorkflowView workflow, CheckReport report) {
      return new WorkflowDeliveryView(workflow.scenario(), workflow.workflowId(), workflow.file(),
            ContractCorrections.digest(workflow.document()), DeliveryVerdict.of(report));
   }
}
