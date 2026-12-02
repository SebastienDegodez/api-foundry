package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.stream.Stream;

/**
 * What techniques report besides their examples, in design order: the fields
 * they could not cover (E1.2, E1.12) and the notices on operations they report
 * instead of inventing an example (E1.2).
 */
public record DesignReport(List<CoverageGap> gaps, List<DesignNotice> notices) {
   /**
    * Each gap once: a parameter and a body field of the same name are one field.
    */
   public DesignReport {
      gaps = gaps.stream().distinct().toList();
      notices = List.copyOf(notices);
   }

   static DesignReport none() {
      return new DesignReport(List.of(), List.of());
   }

   /** This report followed by the other one. */
   DesignReport plus(DesignReport other) {
      return new DesignReport(concat(gaps, other.gaps), concat(notices, other.notices));
   }

   private static <T> List<T> concat(List<T> first, List<T> second) {
      return Stream.concat(first.stream(), second.stream()).toList();
   }
}
