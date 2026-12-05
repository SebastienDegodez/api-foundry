package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.List;
import java.util.Set;
import java.util.stream.Collectors;
import java.util.stream.Stream;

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

   /**
    * Every scenario read, once each as the linker met it: the linked ones in link
    * order, then the uncovered ones. Two scenarios of the same name are two.
    */
   public List<ScenarioReference> scenarios() {
      return Stream.concat(links.stream().map(link -> link.scenario().reference()), uncoveredScenarios().stream())
            .toList();
   }

   /**
    * The operations of the contract the scenarios link to, once each in link
    * order.
    */
   public List<OperationKey> linkedOperations() {
      return links.stream().map(ScenarioLink::operation).distinct().toList();
   }

   /**
    * The linked scenarios no example cites, once each in link order: an operation
    * the contract lacks, or one without success response, gives none (E1.3). The
    * Gherkin coverage counts them unlinked from any example (E5.2).
    */
   public List<ScenarioReference> withoutExample(ExampleSet examples) {
      Set<ScenarioReference> cited = examples.stream().flatMap(example -> example.scenario().stream())
            .map(ScenarioTrace::reference).collect(Collectors.toSet());
      return links.stream().map(link -> link.scenario().reference()).distinct()
            .filter(reference -> !cited.contains(reference)).toList();
   }
}
