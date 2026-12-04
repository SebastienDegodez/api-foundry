package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.contract.api.ContractLinksProposal;
import io.github.qa.foundry.application.contract.api.ProposeContractLinks;
import io.github.qa.foundry.application.contract.api.ProposeContractLinksHandler;
import io.github.qa.foundry.application.contract.api.ProposedLinkView;
import io.github.qa.foundry.application.contract.api.ProposedLinkView.ParameterView;
import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflows;
import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflowsHandler;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.DeducedLinkView;
import io.github.qa.foundry.application.design.api.ScenarioWorkflows.ScenarioWorkflowView;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.DiffLine;
import io.github.qa.foundry.application.proposal.query.DeliveryPreview.LineKind;
import io.github.qa.foundry.application.proposal.query.ScenarioWorkflowsPreview.WorkflowDeliveryView;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.proposal.CheckReport;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.FileRevision;
import io.github.qa.foundry.domain.proposal.LineDifferences;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import java.util.function.Predicate;
import java.util.stream.IntStream;

/**
 * Handles {@link PreviewScenarioWorkflows} (E3.3, E1.10, E3.7): the workflows
 * Test design composes and, for each built one, its file, the SHA-256 of its
 * document and the verdict of the checks of E1.10 on it, as before any
 * delivery, the workflows checked together so that the contract is read once;
 * and, when a built workflow chains a link deduced from the traffic, the
 * addition of those links that Contract governance proposes to the contract,
 * its line diff and the SHA-256 of the patched contract. A link whose target
 * has no plain {@code operationId} cannot be written and is refused. Nothing is
 * kept: the downloads compose again from the same uploads and compare the
 * digest.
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
      ScenarioWorkflows workflows = workflows(query.teamSpaceId(), query.contract(), query.features());
      List<ScenarioWorkflowView> built = workflows.workflows().stream().filter(ScenarioWorkflowView::built).toList();
      List<CheckReport> reports = checks.checkEach(
            built.stream().map(workflow -> new WorkflowDelivery(workflow, query.contract()).candidate()).toList());
      return new ScenarioWorkflowsPreview(workflows,
            IntStream.range(0, built.size()).mapToObj(index -> delivery(built.get(index), reports.get(index))).toList(),
            patch(query.contract(), workflows.deducedLinks()).preview());
   }

   ScenarioWorkflows workflows(TeamSpaceId teamSpaceId, ContractDocument contract, List<FeatureDocument> features) {
      return compose.handle(new ComposeScenarioWorkflows(teamSpaceId, contract, features));
   }

   /** The links added to the contract; none when no link is deduced. */
   ContractLinksPatch patch(ContractDocument contract, List<DeducedLinkView> deduced) {
      if (deduced.isEmpty()) {
         return new ContractLinksPatch(ContractLinksPreview.none(), contract.content());
      }
      List<DeducedLinkView> named = deduced.stream().filter(link -> !link.targetId().isEmpty()).toList();
      ContractLinksProposal proposal = links.handle(new ProposeContractLinks(contract.content(),
            named.stream().map(PreviewScenarioWorkflowsHandler::proposed).toList()));
      Predicate<DeducedLinkView> refused = link -> link.targetId().isEmpty()
            || proposal.refused().contains(proposed(link));
      List<DeducedLinkView> added = deduced.stream().filter(refused.negate()).toList();
      String revised = added.isEmpty() ? contract.content() : proposal.revised();
      LineDifferences differences = new FileRevision(contract.content(), revised).differences();
      return new ContractLinksPatch(
            new ContractLinksPreview(contract.name(), added, deduced.stream().filter(refused).toList(),
                  differences.added(), differences.removed(),
                  added.isEmpty()
                        ? List.of()
                        : differences.stream()
                              .map(line -> new DiffLine(LineKind.valueOf(line.change().name()), line.text())).toList(),
                  added.isEmpty() ? "" : ContractCorrections.digest(revised)),
            revised);
   }

   private static ProposedLinkView proposed(DeducedLinkView link) {
      return new ProposedLinkView(
            link.operation(), link.status(), link.targetId(), link.targetId(), link.parameters().stream()
                  .map(parameter -> new ParameterView(parameter.name(), parameter.expression())).toList(),
            link.calls());
   }

   private static WorkflowDeliveryView delivery(ScenarioWorkflowView workflow, CheckReport report) {
      return new WorkflowDeliveryView(workflow.scenario(), workflow.workflowId(), workflow.file(),
            ContractCorrections.digest(workflow.document()), DeliveryVerdict.of(report));
   }
}
