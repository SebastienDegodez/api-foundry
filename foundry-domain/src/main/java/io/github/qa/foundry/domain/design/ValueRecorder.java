package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.List;

/**
 * What an example's values keep while they are resolved: each value with its
 * origin and each note on them, in the order the designer meets them (E1.8).
 */
final class ValueRecorder {
   private final List<ValueTrace> values = new ArrayList<>();
   private final List<ValueNote> notes = new ArrayList<>();

   ExampleValue record(ValuePath path, ResolvedValue resolved) {
      values.add(new ValueTrace(path, resolved.value(), resolved.origin()));
      return resolved.value();
   }

   void note(ValuePath path, String reason) {
      notes.add(new ValueNote(path, reason));
   }

   ValueTraces traces() {
      return new ValueTraces(values, notes);
   }
}
