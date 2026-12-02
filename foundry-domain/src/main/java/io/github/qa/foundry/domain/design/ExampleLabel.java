package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.Optional;

/**
 * What every example and every coverage gap cites: the technique, for a
 * catalogue technique its versioned algorithm (E1.2, E1.12) and, for an example
 * a Gherkin scenario produced, that scenario and how it was linked (E1.3).
 */
public record ExampleLabel(Technique technique, Optional<AlgorithmRef> algorithm, Optional<ScenarioTrace> scenario) {
   public static ExampleLabel of(Technique technique) {
      return new ExampleLabel(technique, technique.algorithm(), Optional.empty());
   }

   /** The label of an example the scenario produced: technique {@code gherkin}. */
   static ExampleLabel of(ScenarioTrace scenario) {
      return new ExampleLabel(Technique.GHERKIN, Optional.empty(), Optional.of(scenario));
   }

   /**
    * What names the examples of the label: the algorithm's identifier, else the
    * technique's code.
    */
   String prefix() {
      return algorithm.map(AlgorithmRef::id).orElseGet(technique::text);
   }
}
