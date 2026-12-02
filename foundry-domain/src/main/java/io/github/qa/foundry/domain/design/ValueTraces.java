package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The resolved values of one example with their origins, and the notes on its
 * values, in the order the designer met them (E1.8).
 */
public record ValueTraces(List<ValueTrace> values, List<ValueNote> notes) {
   public ValueTraces {
      values = List.copyOf(values);
      notes = List.copyOf(notes);
   }

   public static ValueTraces none() {
      return new ValueTraces(List.of(), List.of());
   }
}
