package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Collectors;

/**
 * Links each scenario to an operation (E1.3, PRD §14), from the strongest link
 * to the weakest: its {@code @operation} tag, then a reference mapping naming
 * it, then the first pattern mapping one of its steps matches. A reference into
 * a given feature that names none of its scenarios is an orphan; a scenario
 * nothing links to an operation of the contract is uncovered. Pure: the feature
 * files are never changed and nothing is invented.
 */
public final class ScenarioLinker {
   public ScenarioCoverage link(List<Scenario> scenarios, ScenarioMappings mappings, List<OperationKey> operations) {
      List<ScenarioLink> links = new ArrayList<>();
      List<ScenarioReference> uncovered = new ArrayList<>();
      for (Scenario scenario : scenarios) {
         Optional<ScenarioLink> link = linkOf(scenario, mappings)
               .filter(found -> operations.contains(found.operation()));
         link.ifPresentOrElse(links::add, () -> uncovered.add(scenario.reference()));
      }
      return new ScenarioCoverage(links, orphans(scenarios, mappings), uncovered);
   }

   private static Optional<ScenarioLink> linkOf(Scenario scenario, ScenarioMappings mappings) {
      return scenario.taggedOperation()
            .map(operation -> new ScenarioLink(scenario, operation, LinkOrigin.TAG, new LinkedHashMap<>()))
            .or(() -> byReference(scenario, mappings)).or(() -> byPattern(scenario, mappings));
   }

   private static Optional<ScenarioLink> byReference(Scenario scenario, ScenarioMappings mappings) {
      return mappings.references().stream().filter(mapping -> mapping.reference().equals(scenario.reference()))
            .findFirst().map(mapping -> new ScenarioLink(scenario, mapping.operation(), LinkOrigin.REFERENCE,
                  new LinkedHashMap<>()));
   }

   private static Optional<ScenarioLink> byPattern(Scenario scenario, ScenarioMappings mappings) {
      return mappings.patterns().stream()
            .flatMap(mapping -> scenario.steps().stream().flatMap(step -> mapping.pattern().match(step).stream())
                  .findFirst()
                  .map(captured -> new ScenarioLink(scenario, mapping.operation(), LinkOrigin.PATTERN, captured))
                  .stream())
            .findFirst();
   }

   private static List<ScenarioReference> orphans(List<Scenario> scenarios, ScenarioMappings mappings) {
      Set<String> features = scenarios.stream().map(scenario -> scenario.reference().feature())
            .collect(Collectors.toSet());
      Set<ScenarioReference> known = scenarios.stream().map(Scenario::reference).collect(Collectors.toSet());
      return mappings.references().stream().map(ScenarioMappings.ReferenceMapping::reference)
            .filter(reference -> features.contains(reference.feature()) && !known.contains(reference)).distinct()
            .toList();
   }
}
