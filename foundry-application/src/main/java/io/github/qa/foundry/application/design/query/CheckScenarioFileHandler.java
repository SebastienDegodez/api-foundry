package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.design.ScenarioCoverage;
import java.util.List;

/**
 * Handles {@link CheckScenarioFile}: refuses a file longer than the bound
 * ({@link ScenarioFileBounds}) before reading it, links its scenarios to the
 * operations of the contract as a generation would ({@link ScenarioLinks}) and
 * answers how many it holds and how many operations they link to; refuses a
 * file that holds no scenario the reader can read
 * ({@link ScenarioFileWithoutScenario}). Stores nothing.
 */
public final class CheckScenarioFileHandler {
   private final ContractReader contractReader;
   private final ScenarioLinks scenarioLinks;

   public CheckScenarioFileHandler(ContractReader contractReader, ScenarioLinks scenarioLinks) {
      this.contractReader = contractReader;
      this.scenarioLinks = scenarioLinks;
   }

   public ScenarioFileSummary handle(CheckScenarioFile query) {
      FeatureDocument feature = ScenarioFileBounds.bounded(query.feature());
      ScenarioCoverage coverage = scenarioLinks.of(query.teamSpaceId(), contractReader.read(query.contract()),
            List.of(feature));
      int scenarios = coverage.scenarios().size();
      if (scenarios == 0) {
         throw new ScenarioFileWithoutScenario(feature.path());
      }
      return new ScenarioFileSummary(feature.path(), scenarios, coverage.linkedOperations().size());
   }
}
