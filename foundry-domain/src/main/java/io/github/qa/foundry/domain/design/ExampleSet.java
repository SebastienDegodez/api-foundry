package io.github.qa.foundry.domain.design;

import java.util.HashSet;
import java.util.List;
import java.util.Set;
import java.util.function.Predicate;
import java.util.stream.Stream;

/**
 * The examples designed for one contract, in design order (E1.2): no example
 * key twice.
 */
public final class ExampleSet {
   private final List<Example> examples;

   public ExampleSet(List<Example> examples) {
      Set<ExampleKey> keys = new HashSet<>();
      examples.stream().map(Example::key).filter(key -> !keys.add(key)).findFirst().ifPresent(key -> {
         throw new IllegalArgumentException("Two examples are named " + key);
      });
      this.examples = List.copyOf(examples);
   }

   public Stream<Example> stream() {
      return examples.stream();
   }

   /** The examples whose every value the contract accepts (E1.3). */
   public ExampleSet valid() {
      return keeping(Example::isValid);
   }

   /** The examples one of whose values comes from the AI (E4.4). */
   public ExampleSet suggestedByAi() {
      return keeping(Example::isSuggestedByAi);
   }

   /** The examples none of whose values comes from the AI. */
   public ExampleSet withoutAi() {
      return keeping(example -> !example.isSuggestedByAi());
   }

   public boolean isEmpty() {
      return examples.isEmpty();
   }

   ExampleSet keeping(Predicate<Example> kept) {
      return new ExampleSet(examples.stream().filter(kept).toList());
   }

   ExampleSet plus(ExampleSet other) {
      return new ExampleSet(Stream.concat(examples.stream(), other.examples.stream()).toList());
   }
}
