package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.List;
import java.util.Optional;

/**
 * The calls a divergence concerns and its evidence (E2.9): the trace ids of the
 * first {@value #MOST_TRACES} calls that have one, in the order received; a
 * call without trace (a HAR call) is counted, never listed.
 */
final class DivergenceEvidence {
   static final int MOST_TRACES = 3;

   private final List<String> traces = new ArrayList<>();
   private int calls;

   void add(Optional<String> trace) {
      calls++;
      trace.filter(found -> traces.size() < MOST_TRACES).ifPresent(traces::add);
   }

   int calls() {
      return calls;
   }

   List<String> traces() {
      return List.copyOf(traces);
   }

   /** The calls concerned not listed as a trace. */
   int unlisted() {
      return calls - traces.size();
   }
}
