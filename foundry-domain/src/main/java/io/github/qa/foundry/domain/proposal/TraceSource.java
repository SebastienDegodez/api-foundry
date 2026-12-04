package io.github.qa.foundry.domain.proposal;

import java.util.Optional;

/**
 * Where a review item is traced from, the review's « Traced from »: the
 * scenario it comes from, if any (E1.3), and the observed calls it stands for,
 * if any (E2.16).
 */
public record TraceSource(Optional<ScenarioProvenance> scenario, Optional<RepresentedCalls> calls) {
   /** The source of an item a scenario produced, or none. */
   public static TraceSource of(Optional<ScenarioProvenance> scenario) {
      return new TraceSource(scenario, Optional.empty());
   }
}
