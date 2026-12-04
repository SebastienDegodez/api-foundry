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

   /**
    * The same traces with {@code trace} in place of the values and the notes at
    * its path or within it (E2.14, E2.15).
    */
   ValueTraces traced(ValueTrace trace) {
      return new ValueTraces(Stream
            .concat(values.stream().filter(value -> !value.path().isWithin(trace.path())), Stream.of(trace)).toList(),
            notes.stream().filter(note -> !note.path().isWithin(trace.path())).toList());
   }

   /**
    * The same traces with {@code trace} added after them, its notes kept: the
    * value of a field nothing else traced (E2.3).
    */
   ValueTraces plus(ValueTrace trace) {
      return new ValueTraces(Stream.concat(values.stream(), Stream.of(trace)).toList(), notes);
   }

   /** Whether a value at that path, or within it, is traced. */
   boolean traces(ValuePath path) {
      return values.stream().anyMatch(trace -> trace.path().isWithin(path));
   }

   /** The same traces with these notes added. */
   ValueTraces noted(List<ValueNote> added) {
      return new ValueTraces(values, Stream.concat(notes.stream(), added.stream()).toList());
   }

   /** Whether one of its values comes from the AI (E4.4). */
   boolean holdsAiValue() {
      return values.stream().anyMatch(trace -> trace.origin().rank() == ValueRank.AI);
   }

   public static ValueTraces none() {
      return new ValueTraces(List.of(), List.of());
   }
}
