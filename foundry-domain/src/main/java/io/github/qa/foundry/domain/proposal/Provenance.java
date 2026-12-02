package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.Optional;

/**
 * What produced a review item: the technique, as text ({@code nominal}), and
 * the versioned algorithm it ran when it has one (E1.12). A later story adds
 * the value origins (E1.8).
 */
public record Provenance(String technique, Optional<AlgorithmRef> algorithm) {
   /** The provenance of a technique that runs no catalogue algorithm. */
   public Provenance(String technique) {
      this(technique, Optional.empty());
   }
}
