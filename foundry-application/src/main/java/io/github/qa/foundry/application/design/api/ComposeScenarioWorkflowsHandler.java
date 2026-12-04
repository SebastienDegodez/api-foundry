package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.design.port.GeneratedDocumentWriter;
import io.github.qa.foundry.application.design.port.ScenarioReader;
import io.github.qa.foundry.application.design.port.WorkflowContracts;
import io.github.qa.foundry.application.teamcontext.api.RetrieveGherkinMappingsHandler;
import java.util.List;

/**
 * Handles {@link ComposeScenarioWorkflows} (E3.1 to E3.4).
 */
public final class ComposeScenarioWorkflowsHandler {
   private final ApiChangeRights rights;
   private final ScenarioReader scenarioReader;
   private final RetrieveGherkinMappingsHandler mappings;
   private final WorkflowContracts contracts;
   private final GeneratedDocumentWriter writer;

   public ComposeScenarioWorkflowsHandler(ApiChangeRights rights, ScenarioReader scenarioReader,
         RetrieveGherkinMappingsHandler mappings, WorkflowContracts contracts, GeneratedDocumentWriter writer) {
      this.rights = rights;
      this.scenarioReader = scenarioReader;
      this.mappings = mappings;
      this.contracts = contracts;
      this.writer = writer;
   }

   public ScenarioWorkflows handle(ComposeScenarioWorkflows query) {
      return new ScenarioWorkflows(List.of(), List.of());
   }
}
