package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.contract.api.ProposeContractLinksHandler;
import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflows;
import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflowsHandler;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.ScenarioWorkflowView;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.application.proposal.query.ScenarioWorkflowsPreview.WorkflowDeliveryView;
import io.github.qa.foundry.domain.proposal.CheckReport;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import java.util.List;
import java.util.stream.IntStream;

/**
 * Handles {@link PreviewScenarioWorkflows} (E3.3, E1.10): the workflows Test
 * design composes and, for each built one, its file, the SHA-256 of its
 * document and the verdict of the checks of E1.10 on it, as before any
 * delivery, the workflows checked together so that the contract is read once.
 * Nothing is kept: the download composes again from the same uploads and
 * compares the digest.
 */
public final class PreviewScenarioWorkflowsHandler {
   private final ComposeScenarioWorkflowsHandler compose;
   private final DeliveryChecks checks;
   private final ProposeContractLinksHandler links;

   public PreviewScenarioWorkflowsHandler(ComposeScenarioWorkflowsHandler compose, DeliveryChecks checks,
         ProposeContractLinksHandler links) {
      this.compose = compose;
      this.checks = checks;
      this.links = links;
   }

   public ScenarioWorkflowsPreview handle(PreviewScenarioWorkflows query) {
      ScenarioWorkflows workflows = compose
            .handle(new ComposeScenarioWorkflows(query.teamSpaceId(), query.contract(), query.features()));
      List<ScenarioWorkflowView> built = workflows.workflows().stream().filter(ScenarioWorkflowView::built).toList();
      List<CheckReport> reports = checks.checkEach(
            built.stream().map(workflow -> new WorkflowDelivery(workflow, query.contract()).candidate()).toList());
      return new ScenarioWorkflowsPreview(workflows,
            IntStream.range(0, built.size()).mapToObj(index -> delivery(built.get(index), reports.get(index))).toList(),
            ContractLinksPreview.none());
   }

   private static WorkflowDeliveryView delivery(ScenarioWorkflowView workflow, CheckReport report) {
      return new WorkflowDeliveryView(workflow.scenario(), workflow.workflowId(), workflow.file(),
            ContractCorrections.digest(workflow.document()), DeliveryVerdict.of(report));
   }
}
