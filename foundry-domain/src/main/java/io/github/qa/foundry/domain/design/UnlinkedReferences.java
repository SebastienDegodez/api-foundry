package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * What the links of a team's scenarios leave unlinked (E1.3): the mapping
 * references that name no scenario (orphans) and the scenarios nothing links to
 * an operation of the contract (uncovered).
 */
public record UnlinkedReferences(List<ScenarioReference> orphanReferences, List<ScenarioReference> uncoveredScenarios) {
   public UnlinkedReferences {
      orphanReferences = List.copyOf(orphanReferences);
      uncoveredScenarios = List.copyOf(uncoveredScenarios);
   }
}
