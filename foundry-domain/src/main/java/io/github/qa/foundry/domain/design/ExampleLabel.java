package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.Optional;

/**
 * What every example and every coverage gap cites: the technique and, for a
 * catalogue technique, its versioned algorithm (E1.2, E1.12).
 */
public record ExampleLabel(Technique technique, Optional<AlgorithmRef> algorithm) {
   public static ExampleLabel of(Technique technique) {
      return new ExampleLabel(technique, technique.algorithm());
   }

   /**
    * What names the examples of the label: the algorithm's identifier, else the
    * technique's code.
    */
   String prefix() {
      return algorithm.map(AlgorithmRef::id).orElseGet(technique::text);
   }
}
