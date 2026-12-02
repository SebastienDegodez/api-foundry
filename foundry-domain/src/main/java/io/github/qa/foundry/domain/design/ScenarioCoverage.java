package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * What the links of a team's scenarios cover (E1.3): the linked scenarios, the
 * mapping references that name no scenario (orphans) and the scenarios nothing
 * links to an operation of the contract (uncovered). Nothing is invented for
 * either.
 */
public record ScenarioCoverage(List<ScenarioLink> links, List<ScenarioReference> orphanReferences,
      List<ScenarioReference> uncoveredScenarios) {
   public ScenarioCoverage {
      links = List.copyOf(links);
      orphanReferences = List.copyOf(orphanReferences);
      uncoveredScenarios = List.copyOf(uncoveredScenarios);
   }
}
