package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.stream.Stream;

/** The examples designed for one contract, in contract order (E1.2). */
public final class ExampleSet {
   private final List<Example> examples;

   public ExampleSet(List<Example> examples) {
      this.examples = List.copyOf(examples);
   }

   public Stream<Example> stream() {
      return examples.stream();
   }

   /** The examples whose every value the contract accepts. */
   public ExampleSet valid() {
      return new ExampleSet(examples.stream().filter(Example::isValid).toList());
   }
}
