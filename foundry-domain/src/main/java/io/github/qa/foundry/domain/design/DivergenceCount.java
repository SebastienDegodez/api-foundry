package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** The calls of a divergence, its evidence and the values it names (E2.9). */
final class DivergenceCount {
   private final DivergenceEvidence evidence = new DivergenceEvidence();
   private final ValueTally values = new ValueTally();

   void add(FindingDetail detail, Optional<String> trace) {
      evidence.add(trace);
      detail.value().ifPresent(values::add);
   }

   DivergenceEvidence evidence() {
      return evidence;
   }

   ValueTally values() {
      return values;
   }
}
