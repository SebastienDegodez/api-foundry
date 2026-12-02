package io.github.qa.foundry.domain.proposal;

import java.util.List;
import java.util.Optional;

/**
 * What produced a review item: the technique, as text ({@code nominal},
 * {@code gherkin}), its values with their origins and the notes on them (E1.8),
 * and the scenario it comes from, if any (E1.3). A later story adds the
 * algorithm reference (E1.12).
 */
public record Provenance(String technique, List<ValueProvenance> values, List<ItemNote> notes,
      Optional<ScenarioProvenance> scenario) {
   public Provenance {
      values = List.copyOf(values);
      notes = List.copyOf(notes);
   }

   /** The provenance of an item no scenario produced. */
   public Provenance(String technique, List<ValueProvenance> values, List<ItemNote> notes) {
      this(technique, values, notes, Optional.empty());
   }

   /** The provenance of an item whose values are not traced. */
   public Provenance(String technique) {
      this(technique, List.of(), List.of());
   }
}
