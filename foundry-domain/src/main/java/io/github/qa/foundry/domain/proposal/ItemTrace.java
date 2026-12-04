package io.github.qa.foundry.domain.proposal;

import java.util.List;
import java.util.Optional;

/**
 * Where a review item's content comes from: its values with their origins and
 * the notes on them (E1.8), and what it is traced from: the scenario it comes
 * from (E1.3), the observed calls it stands for (E2.16).
 */
public record ItemTrace(ItemValues traced, TraceSource source) {
   ItemTrace corrected(Correction correction) {
      return new ItemTrace(traced.corrected(correction), source);
   }

   Optional<ScenarioProvenance> scenario() {
      return source.scenario();
   }

   Optional<RepresentedCalls> calls() {
      return source.calls();
   }

   List<ValueProvenance> values() {
      return traced.values();
   }

   List<ItemNote> notes() {
      return traced.notes();
   }
}
