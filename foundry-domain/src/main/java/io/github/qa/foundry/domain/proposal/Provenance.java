package io.github.qa.foundry.domain.proposal;

import io.github.qa.foundry.domain.shared.AlgorithmRef;
import java.util.List;
import java.util.Optional;

/**
 * What produced a review item: the technique, as text ({@code nominal}), the
 * versioned algorithm it ran when it has one (E1.12), and its values with their
 * origins and the notes on them (E1.8), and the scenario it comes from, if any
 * (E1.3).
 */
public record Provenance(String technique, Optional<AlgorithmRef> algorithm, ItemValues traced,
      Optional<ScenarioProvenance> scenario) {
   /** The provenance of an item no scenario produced. */
   public Provenance(String technique, Optional<AlgorithmRef> algorithm, ItemValues traced) {
      this(technique, algorithm, traced, Optional.empty());
   }

   /** The provenance of a technique that runs no catalogue algorithm, untraced. */
   public Provenance(String technique) {
      this(technique, Optional.empty());
   }

   /** The provenance of an item whose values are not traced. */
   public Provenance(String technique, Optional<AlgorithmRef> algorithm) {
      this(technique, algorithm, ItemValues.none());
   }

   public List<ValueProvenance> values() {
      return traced.values();
   }

   public List<ItemNote> notes() {
      return traced.notes();
   }
}
