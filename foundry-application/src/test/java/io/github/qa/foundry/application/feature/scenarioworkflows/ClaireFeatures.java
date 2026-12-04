package io.github.qa.foundry.application.feature.scenarioworkflows;

import io.github.qa.foundry.application.design.port.ScenarioReader;
import io.github.qa.foundry.domain.design.FeatureDocument;
import io.github.qa.foundry.domain.design.Scenario;
import io.github.qa.foundry.domain.design.ScenarioRows;
import io.github.qa.foundry.domain.design.ScenarioSteps;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/**
 * Claire's feature files: each path with its {@code Background} steps and its
 * scenarios, read back as the io.cucumber:gherkin reader reads them, each
 * scenario keeping the background steps apart from its own (in-memory double of
 * the {@code ScenarioReader}; the real reader is proven by
 * {@code CucumberScenarioReaderTest} and the walking skeleton on the reference
 * {@code order-flow.feature}).
 */
public final class ClaireFeatures implements ScenarioReader {
   private final Map<String, List<Scenario>> scenarios = new LinkedHashMap<>();
   private final Map<String, List<String>> backgrounds = new LinkedHashMap<>();

   void background(String path, List<String> steps) {
      backgrounds.put(path, List.copyOf(steps));
      scenarios.computeIfAbsent(path, none -> new ArrayList<>());
   }

   void scenario(String path, String name, List<String> steps) {
      scenarios.computeIfAbsent(path, none -> new ArrayList<>()).add(Scenario.of(path, name, List.of(),
            new ScenarioSteps(backgrounds.getOrDefault(path, List.of()), steps), new ScenarioRows(List.of())));
   }

   List<FeatureDocument> documents() {
      return scenarios.keySet().stream().map(path -> new FeatureDocument(path, "Feature: " + path)).toList();
   }

   @Override
   public List<Scenario> read(FeatureDocument feature) {
      return List.copyOf(scenarios.getOrDefault(feature.path(), List.of()));
   }
}
