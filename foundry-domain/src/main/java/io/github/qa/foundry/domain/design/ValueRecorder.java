package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/**
 * What an example's values keep while they are resolved: each value with its
 * origin and each note on them, in the order the designer meets them (E1.8).
 */
final class ValueRecorder {
   private final List<ValueTrace> values = new ArrayList<>();
   private final List<ValueNote> notes = new ArrayList<>();

   ExampleValue record(ValuePath path, ResolvedValue resolved) {
      values.add(new ValueTrace(path, resolved));
      return resolved.value();
   }

   /**
    * The value a technique sets at {@code path}, in place of the value resolved
    * there, if any; after the others otherwise.
    */
   ExampleValue replace(ValuePath path, ResolvedValue resolved) {
      ValueTrace trace = new ValueTrace(path, resolved);
      int index = values.stream().map(ValueTrace::path).toList().indexOf(path);
      if (index < 0) {
         values.add(trace);
         return resolved.value();
      }
      values.set(index, trace);
      return resolved.value();
   }

   /** The value already recorded at the first of these paths that has one. */
   Optional<ResolvedValue> recorded(List<ValuePath> paths) {
      return paths.stream().flatMap(path -> values.stream().filter(trace -> trace.path().equals(path))).findFirst()
            .map(ValueTrace::resolved);
   }

   void note(ValuePath path, String reason) {
      notes.add(new ValueNote(path, reason));
   }

   ValueTraces traces() {
      return new ValueTraces(values, notes);
   }
}
