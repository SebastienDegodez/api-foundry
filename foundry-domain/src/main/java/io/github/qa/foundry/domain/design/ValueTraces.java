package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.stream.Stream;

/**
 * The resolved values of one example with their origins, and the notes on its
 * values, in the order the designer met them (E1.8).
 */
public record ValueTraces(List<ValueTrace> values, List<ValueNote> notes) {
   public ValueTraces {
      values = List.copyOf(values);
      notes = List.copyOf(notes);
   }

   /**
    * Its values but those at {@code path} or within it, which the example does not
    * keep; its notes unchanged.
    */
   ValueTraces without(ValuePath path) {
      return new ValueTraces(values.stream().filter(trace -> !trace.path().isWithin(path)).toList(), notes);
   }

   /** The same traces with these notes added. */
   ValueTraces noted(List<ValueNote> added) {
      return new ValueTraces(values, Stream.concat(notes.stream(), added.stream()).toList());
   }

   public static ValueTraces none() {
      return new ValueTraces(List.of(), List.of());
   }
}
