package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.ContractReader;

/**
 * Handles {@link CheckScenarioFile}; stores nothing.
 */
public final class CheckScenarioFileHandler {
   private final ContractReader contractReader;
   private final ScenarioLinks scenarioLinks;

   public CheckScenarioFileHandler(ContractReader contractReader, ScenarioLinks scenarioLinks) {
      this.contractReader = contractReader;
      this.scenarioLinks = scenarioLinks;
   }

   public ScenarioFileSummary handle(CheckScenarioFile query) {
      return new ScenarioFileSummary("", 0, 0);
   }
}
