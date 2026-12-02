package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * What the links of a team's scenarios cover (E1.3): the linked scenarios, and
 * what stays unlinked: the mapping references that name no scenario (orphans)
 * and the scenarios nothing links to an operation of the contract (uncovered).
 * Nothing is invented for either.
 */
public record ScenarioCoverage(List<ScenarioLink> links, UnlinkedReferences unlinked) {
   public ScenarioCoverage {
      links = List.copyOf(links);
   }

   public ScenarioCoverage(List<ScenarioLink> links, List<ScenarioReference> orphanReferences,
         List<ScenarioReference> uncoveredScenarios) {
      this(links, new UnlinkedReferences(orphanReferences, uncoveredScenarios));
   }

   /** The mapping references that name no scenario. */
   public List<ScenarioReference> orphanReferences() {
      return unlinked.orphanReferences();
   }

   /** The scenarios nothing links to an operation of the contract. */
   public List<ScenarioReference> uncoveredScenarios() {
      return unlinked.uncoveredScenarios();
   }
}
