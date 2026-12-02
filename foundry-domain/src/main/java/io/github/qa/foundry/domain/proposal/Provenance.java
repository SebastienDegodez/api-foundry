package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * What produced a review item: the technique, as text ({@code nominal}), its
 * values with their origins and the notes on them (E1.8). A later story adds
 * the algorithm reference (E1.12).
 */
public record Provenance(String technique, List<ValueProvenance> values, List<ItemNote> notes) {
   public Provenance {
      values = List.copyOf(values);
      notes = List.copyOf(notes);
   }

   /** The provenance of an item whose values are not traced. */
   public Provenance(String technique) {
      this(technique, List.of(), List.of());
   }
}
