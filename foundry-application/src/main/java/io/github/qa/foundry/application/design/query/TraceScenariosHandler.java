package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.domain.design.ScenarioCoverage;

/**
 * Handles {@link TraceScenarios}: reads the contract and links the scenarios to
 * its operations; stores nothing.
 */
public final class TraceScenariosHandler {
   private final ContractReader contractReader;
   private final ScenarioLinks scenarioLinks;

   public TraceScenariosHandler(ContractReader contractReader, ScenarioLinks scenarioLinks) {
      this.contractReader = contractReader;
      this.scenarioLinks = scenarioLinks;
   }

   public ScenarioCoverage handle(TraceScenarios query) {
      return scenarioLinks.of(query.teamSpaceId(), contractReader.read(query.contract()), query.features());
   }
}
