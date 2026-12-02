package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.stream.Stream;

/** The examples designed for one contract, in design order (E1.2). */
public final class ExampleSet {
   private final List<Example> examples;

   public ExampleSet(List<Example> examples) {
      this.examples = List.copyOf(examples);
   }

   public Stream<Example> stream() {
      return examples.stream();
   }

   ExampleSet plus(ExampleSet other) {
      return new ExampleSet(Stream.concat(examples.stream(), other.examples.stream()).toList());
   }
}
