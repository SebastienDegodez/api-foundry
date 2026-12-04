package io.github.qa.foundry.application.feature.scenarioworkflows;

import io.github.qa.foundry.application.design.port.ScenarioReader;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.design.Scenario;
import io.github.qa.foundry.domain.design.ScenarioRows;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/**
 * Claire's feature files: each path with its scenarios, read back as the
 * io.cucumber:gherkin reader reads them (in-memory double of the
 * {@code ScenarioReader}; the real reader is proven by the walking skeleton on
 * the reference {@code order-flow.feature}).
 */
final class ClaireFeatures implements ScenarioReader {
   private final Map<String, List<Scenario>> scenarios = new LinkedHashMap<>();

   void scenario(String path, String name, List<String> steps) {
      scenarios.computeIfAbsent(path, none -> new ArrayList<>())
            .add(Scenario.of(path, name, List.of(), steps, new ScenarioRows(List.of())));
   }

   List<FeatureDocument> documents() {
      return scenarios.keySet().stream().map(path -> new FeatureDocument(path, "Feature: " + path)).toList();
   }

   @Override
   public List<Scenario> read(FeatureDocument feature) {
      return List.copyOf(scenarios.getOrDefault(feature.path(), List.of()));
   }
}
