package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.SequencedMap;

/**
 * A scenario linked to an operation (E1.3): the scenario with the values the
 * matching step pattern captured, by field name, and the operation it is linked
 * to with the origin of the link.
 */
public record ScenarioLink(MatchedScenario matched, OperationLink target) {
   public ScenarioLink(Scenario scenario, OperationKey operation, LinkOrigin origin,
         SequencedMap<String, String> captured) {
      this(new MatchedScenario(scenario, captured), new OperationLink(operation, origin));
   }

   public Scenario scenario() {
      return matched.scenario();
   }

   /** The values the matching step pattern captured, by field name. */
   public SequencedMap<String, String> captured() {
      return matched.captured();
   }

   public OperationKey operation() {
      return target.operation();
   }

   public LinkOrigin origin() {
      return target.origin();
   }

   ScenarioTrace trace() {
      return new ScenarioTrace(matched.reference(), target.origin());
   }
}
