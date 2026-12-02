package io.github.qa.foundry.domain.proposal;

import java.util.List;
import java.util.Optional;

/**
 * Where a review item's content comes from: its values with their origins and
 * the notes on them (E1.8), and the scenario it comes from, if any (E1.3).
 */
public record ItemTrace(ItemValues traced, Optional<ScenarioProvenance> scenario) {
   ItemTrace corrected(Correction correction) {
      return new ItemTrace(traced.corrected(correction), scenario);
   }

   List<ValueProvenance> values() {
      return traced.values();
   }

   List<ItemNote> notes() {
      return traced.notes();
   }
}
