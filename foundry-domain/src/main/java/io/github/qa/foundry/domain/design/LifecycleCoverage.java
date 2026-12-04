package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.stream.Stream;

/**
 * The coverage of the lifecycles of a contract in transitions (E3.5): covered
 * on possible, and the declared transitions no example describes, the ones left
 * to describe, in file order.
 */
public record LifecycleCoverage(TransitionTally tally, List<DeclaredTransition> missing) {
   public LifecycleCoverage {
      missing = List.copyOf(missing);
   }

   static LifecycleCoverage none() {
      return new LifecycleCoverage(TransitionTally.none(), List.of());
   }

   LifecycleCoverage plus(LifecycleCoverage other) {
      return new LifecycleCoverage(tally.plus(other.tally),
            Stream.concat(missing.stream(), other.missing.stream()).toList());
   }
}
