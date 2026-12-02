package io.github.qa.foundry.application.feature.gherkintraceability;

import io.github.qa.foundry.application.design.port.ScenarioReader;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.design.Scenario;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/**
 * In-memory double of the scenario reader: answers the scenarios a step
 * prepared for a feature path. The real io.cucumber:gherkin reader is proven by
 * the foundry-app integration tests on the reference feature files.
 */
final class InMemoryScenarioReader implements ScenarioReader {
   private final Map<String, List<Scenario>> scenarios = new HashMap<>();

   void prepare(String featurePath, Scenario scenario) {
      scenarios.computeIfAbsent(featurePath, path -> new ArrayList<>()).add(scenario);
   }

   @Override
   public List<Scenario> read(FeatureDocument feature) {
      return List.copyOf(scenarios.getOrDefault(feature.path(), List.of()));
   }
}
