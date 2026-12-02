package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.SequencedMap;

/**
 * A linked scenario, and the values the matching step pattern captured, by
 * field name; none for a link by tag or reference (E1.3).
 */
public record MatchedScenario(Scenario scenario, SequencedMap<String, String> captured) {
   public MatchedScenario {
      captured = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(captured));
   }

   ScenarioReference reference() {
      return scenario.reference();
   }
}
