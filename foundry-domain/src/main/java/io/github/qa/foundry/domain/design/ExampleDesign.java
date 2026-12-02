package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.function.Predicate;

/**
 * What techniques designed, in design order: the examples, and the report of
 * the fields they could not cover (E1.2, E1.12) and of the notices on
 * operations they report instead of inventing an example (E1.2).
 */
public record ExampleDesign(ExampleSet examples, DesignReport report) {
   public ExampleDesign(ExampleSet examples, List<CoverageGap> gaps, List<DesignNotice> notices) {
      this(examples, new DesignReport(gaps, notices));
   }

   public static ExampleDesign none() {
      return of(List.of());
   }

   /** A design of these examples, with nothing to report. */
   static ExampleDesign of(List<Example> examples) {
      return new ExampleDesign(new ExampleSet(examples), DesignReport.none());
   }

   /** The fields the techniques could not cover, in design order. */
   public List<CoverageGap> gaps() {
      return report.gaps();
   }

   /** The notices on operations, in design order. */
   public List<DesignNotice> notices() {
      return report.notices();
   }

   /** This design followed by the other one. */
   public ExampleDesign plus(ExampleDesign other) {
      return new ExampleDesign(examples.plus(other.examples), report.plus(other.report));
   }

   /** This design keeping only the examples the predicate accepts. */
   ExampleDesign keeping(Predicate<Example> kept) {
      return new ExampleDesign(examples.keeping(kept), report);
   }
}
