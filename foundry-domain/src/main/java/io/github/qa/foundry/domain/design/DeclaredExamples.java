package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.Optional;
import java.util.SequencedMap;

/** The examples a contract declares for a body, by name, in contract order. */
public final class DeclaredExamples {
   private final SequencedMap<String, ExampleValue> examples;

   public DeclaredExamples(SequencedMap<String, ExampleValue> examples) {
      this.examples = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(examples));
   }

   public static DeclaredExamples none() {
      return new DeclaredExamples(new LinkedHashMap<>());
   }

   Optional<ExampleValue> first() {
      return examples.sequencedValues().stream().findFirst();
   }
}
