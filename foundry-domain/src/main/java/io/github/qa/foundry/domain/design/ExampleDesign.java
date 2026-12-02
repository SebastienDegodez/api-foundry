package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.function.Predicate;
import java.util.stream.Stream;

/**
 * What techniques designed, in design order: the examples, the fields they
 * could not cover (E1.2, E1.12) and the notices on operations they report
 * instead of inventing an example (E1.2).
 */
public record ExampleDesign(ExampleSet examples, List<CoverageGap> gaps, List<DesignNotice> notices) {
   public ExampleDesign {
      gaps = List.copyOf(gaps);
      notices = List.copyOf(notices);
   }

   public static ExampleDesign none() {
      return of(List.of());
   }

   /** A design of these examples, with nothing to report. */
   static ExampleDesign of(List<Example> examples) {
      return new ExampleDesign(new ExampleSet(examples), List.of(), List.of());
   }

   /** This design followed by the other one. */
   public ExampleDesign plus(ExampleDesign other) {
      return new ExampleDesign(examples.plus(other.examples), concat(gaps, other.gaps), concat(notices, other.notices));
   }

   /** This design keeping only the examples the predicate accepts. */
   ExampleDesign keeping(Predicate<Example> kept) {
      return new ExampleDesign(examples.keeping(kept), gaps, notices);
   }

   private static <T> List<T> concat(List<T> first, List<T> second) {
      return Stream.concat(first.stream(), second.stream()).toList();
   }
}
