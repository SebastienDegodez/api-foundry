package io.github.qa.foundry.app.workflows;

import io.github.qa.foundry.application.design.api.ApiChangeRights;
import io.github.qa.foundry.application.design.api.ComposeScenarioWorkflowsHandler;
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
 * decision's preview and download wired to it and to the checks of E1.10.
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
   ComposeScenarioWorkflowsHandler composeScenarioWorkflows(ApiChangeRights rights, ScenarioReader scenarioReader,
         TeamMappings teamMappings, WorkflowContracts contracts, GeneratedDocumentWriter writer) {
      return new ComposeScenarioWorkflowsHandler(rights, scenarioReader,
            new RetrieveGherkinMappingsHandler(teamMappings), contracts, writer);
   }

   @Produces
   @Singleton
   PreviewScenarioWorkflowsHandler previewScenarioWorkflows(ComposeScenarioWorkflowsHandler compose,
         DeliveryChecks checks) {
      return new PreviewScenarioWorkflowsHandler(compose, checks);
   }

   @Produces
   @Singleton
   DownloadScenarioWorkflowHandler downloadScenarioWorkflow(ComposeScenarioWorkflowsHandler compose,
         DeliveryChecks checks) {
      return new DownloadScenarioWorkflowHandler(compose, checks);
   }
}
