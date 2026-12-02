package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.stream.Stream;

/**
 * What designers produced: the examples, in design order, and what they could
 * not cover.
 */
public record ExampleDesign(ExampleSet examples, List<CoverageGap> gaps) {
   public ExampleDesign {
      gaps = List.copyOf(gaps);
   }

   public static ExampleDesign none() {
      return new ExampleDesign(new ExampleSet(List.of()), List.of());
   }

   /** This design followed by the other one. */
   public ExampleDesign plus(ExampleDesign other) {
      return new ExampleDesign(examples.plus(other.examples),
            Stream.concat(gaps.stream(), other.gaps.stream()).toList());
   }
}
