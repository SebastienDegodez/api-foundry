package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.SequencedMap;

/**
 * A scenario linked to an operation, the origin of the link, and the values the
 * matching step pattern captured, by field name (E1.3).
 */
public record ScenarioLink(Scenario scenario, OperationKey operation, LinkOrigin origin,
      SequencedMap<String, String> captured) {
   public ScenarioLink {
      captured = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(captured));
   }

   ScenarioTrace trace() {
      return new ScenarioTrace(scenario.reference(), origin);
   }
}
