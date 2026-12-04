package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ScenarioWorkflows.ScenarioWorkflowView;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.proposal.CoverageReport;
import io.github.qa.foundry.domain.proposal.DeliveryCandidate;
import io.github.qa.foundry.domain.proposal.DeliveryContent;
import io.github.qa.foundry.domain.proposal.FileStem;
import io.github.qa.foundry.domain.proposal.ProposalSubject;
import io.github.qa.foundry.domain.proposal.ProposedContent;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import io.github.qa.foundry.domain.proposal.PullRequestText;
import io.github.qa.foundry.domain.proposal.SourceContract;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.List;
import java.util.Optional;

/**
 * The delivery of an Arazzo workflow built from a scenario, a lifecycle or
 * correlated traffic (E3.3, E1.10): its file {@code arazzo/<id>.arazzo.yaml} as
 * the one delivered file, the uploaded contract as the contract of the
 * delivery, so that the checks of E1.10 read the workflow beside the operations
 * it calls.
 */
record WorkflowDelivery(ScenarioWorkflowView workflow, ContractDocument contract) {
   static final String VERSION = "1.0.0";

   DeliveryCandidate candidate() {
      ProposedContent content = new ProposedContent(
            new ProposalSubject(ApiIdentity.of(workflow.workflowId(), VERSION), new FileStem(workflow.workflowId())),
            new ProposedFiles(List.of(new ProposedFile(workflow.file(), workflow.document()))),
            new CoverageReport(List.of()));
      return new DeliveryCandidate(
            new DeliveryContent(content,
                  new PullRequestText(workflow.file(),
                        "Arazzo workflow built from " + origin(workflow.builtFrom()) + ": " + workflow.file())),
            Optional.of(new SourceContract(contract.name(), contract.content())));
   }

   /** What the workflow is built from, in the words of its pull request. */
   static String origin(String builtFrom) {
      return switch (builtFrom) {
         case "traffic" -> "correlated traffic";
         case "state-transitions" -> "a resource lifecycle";
         default -> "a Gherkin scenario";
      };
   }

   /**
    * The file's name without its folder: {@code payer-une-commande.arazzo.yaml}.
    */
   String fileName() {
      return workflow.file().substring(workflow.file().lastIndexOf('/') + 1);
   }
}
