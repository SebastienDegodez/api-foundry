package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * The values of a review item with their origins, and the notes on them, in the
 * order the producer met them (E1.8).
 */
public record ItemValues(List<ValueProvenance> values, List<ItemNote> notes) {
   public ItemValues {
      values = List.copyOf(values);
      notes = List.copyOf(notes);
   }

   /**
    * The same values, the one at the correction's path replaced by its value from
    * the reviewer (E5.1).
    */
   ItemValues corrected(Correction correction) {
      return new ItemValues(values.stream().map(correction::applyTo).toList(), notes);
   }

   public static ItemValues none() {
      return new ItemValues(List.of(), List.of());
   }
}
