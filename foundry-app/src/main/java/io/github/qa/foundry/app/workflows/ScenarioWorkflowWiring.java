package io.github.qa.foundry.app.workflows;

import io.github.qa.foundry.application.contract.api.ProposeContractLinksHandler;
import io.github.qa.foundry.application.contract.port.ContractEditor;
import io.github.qa.foundry.application.proposal.query.DownloadContractLinksHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinksHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamLinkFiles;
import io.github.qa.foundry.application.traffic.api.ListObservedExchangesHandler;
import io.github.qa.foundry.infrastructure.filesystem.FileSystemTeamLinks;
import io.github.qa.foundry.infrastructure.filesystem.FileSystemTeamTransitions;
import io.github.qa.foundry.application.design.api.ReportTransitionCoverageHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamTransitionsHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamTransitionFiles;
import java.nio.file.Path;
import org.eclipse.microprofile.config.inject.ConfigProperty;

import io.github.qa.foundry.application.design.api.ApiChangeRights;
import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflowsHandler;
import io.github.qa.foundry.application.design.api.ComposeTrafficWorkflowsHandler;
import io.github.qa.foundry.application.proposal.query.DownloadTrafficWorkflowHandler;
import io.github.qa.foundry.application.proposal.query.PreviewTrafficWorkflowsHandler;
import io.github.qa.foundry.application.design.port.GeneratedDocumentWriter;
import io.github.qa.foundry.application.design.port.ScenarioReader;
import io.github.qa.foundry.application.design.port.WorkflowContracts;
import io.github.qa.foundry.application.proposal.query.DownloadScenarioWorkflowHandler;
import io.github.qa.foundry.application.proposal.query.PreviewScenarioWorkflowsHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGherkinMappingsHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamMappings;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import io.github.qa.foundry.infrastructure.openapi.SwaggerWorkflowContracts;
import jakarta.enterprise.inject.Produces;
import jakarta.inject.Singleton;

/**
 * Composition root of the Arazzo workflows built from Gherkin scenarios (E3.1
 * to E3.4): Test design's {@code ComposeScenarioWorkflows} wired to the
 * ownership rule, the Gherkin reader, the team's step patterns, the
 * swagger-parser reading of the contract and the YAML writer; Proposal and
 * decision's preview and download wired to it and to the checks of E1.10. The
 * links the team declares and the exchanges it keeps (E3.4) join the
 * composition; the contract editor patches the links deduced from traffic
 * (E3.7). The workflows of the journeys the traffic correlates (E3.1, §14 H9)
 * are composed from the same contract reading, links and exchanges, and
 * previewed and downloaded the same way.
 */
@Singleton
public class ScenarioWorkflowWiring {
   @Produces
   @Singleton
   WorkflowContracts workflowContracts() {
      return new SwaggerWorkflowContracts();
   }

   @Produces
   @Singleton
   TeamLinkFiles teamLinkFiles(@ConfigProperty(name = "foundry.team-spaces.directory") Path directory) {
      return new FileSystemTeamLinks(directory);
   }

   @Produces
   @Singleton
   TeamTransitionFiles teamTransitionFiles(@ConfigProperty(name = "foundry.team-spaces.directory") Path directory) {
      return new FileSystemTeamTransitions(directory);
   }

   @Produces
   @Singleton
   ReportTransitionCoverageHandler reportTransitionCoverage(WorkflowContracts contracts, TeamLinkFiles teamLinks,
         TeamTransitionFiles teamTransitions) {
      return new ReportTransitionCoverageHandler(contracts, new RetrieveTeamLinksHandler(teamLinks),
            new RetrieveTeamTransitionsHandler(teamTransitions));
   }

   @Produces
   @Singleton
   ComposeScenarioWorkflowsHandler composeScenarioWorkflows(ApiChangeRights rights, ScenarioReader scenarioReader,
         TeamMappings teamMappings, WorkflowContracts contracts, GeneratedDocumentWriter writer,
         TeamLinkFiles teamLinks, ListObservedExchangesHandler observedExchanges) {
      return new ComposeScenarioWorkflowsHandler(rights, scenarioReader,
            new RetrieveGherkinMappingsHandler(teamMappings), contracts, writer,
            new RetrieveTeamLinksHandler(teamLinks), observedExchanges);
   }

   @Produces
   @Singleton
   PreviewScenarioWorkflowsHandler previewScenarioWorkflows(ComposeScenarioWorkflowsHandler compose,
         DeliveryChecks checks, ContractEditor editor) {
      return new PreviewScenarioWorkflowsHandler(compose, checks, new ProposeContractLinksHandler(editor));
   }

   @Produces
   @Singleton
   DownloadContractLinksHandler downloadContractLinks(PreviewScenarioWorkflowsHandler preview) {
      return new DownloadContractLinksHandler(preview);
   }

   @Produces
   @Singleton
   DownloadScenarioWorkflowHandler downloadScenarioWorkflow(ComposeScenarioWorkflowsHandler compose,
         DeliveryChecks checks) {
      return new DownloadScenarioWorkflowHandler(compose, checks);
   }

   @Produces
   @Singleton
   ComposeTrafficWorkflowsHandler composeTrafficWorkflows(ApiChangeRights rights, WorkflowContracts contracts,
         GeneratedDocumentWriter writer, TeamLinkFiles teamLinks, ListObservedExchangesHandler observedExchanges) {
      return new ComposeTrafficWorkflowsHandler(rights, contracts, writer, new RetrieveTeamLinksHandler(teamLinks),
            observedExchanges);
   }

   @Produces
   @Singleton
   PreviewTrafficWorkflowsHandler previewTrafficWorkflows(ComposeTrafficWorkflowsHandler compose,
         DeliveryChecks checks) {
      return new PreviewTrafficWorkflowsHandler(compose, checks);
   }

   @Produces
   @Singleton
   DownloadTrafficWorkflowHandler downloadTrafficWorkflow(ComposeTrafficWorkflowsHandler compose,
         DeliveryChecks checks) {
      return new DownloadTrafficWorkflowHandler(compose, checks);
   }
}
