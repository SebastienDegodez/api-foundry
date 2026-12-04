package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.function.Consumer;

/** The calls an API may take, in arrival order (E2.18). */
public final class CoverageCalls {
   private final List<CoverageCall> calls;

   public CoverageCalls(List<CoverageCall> calls) {
      this.calls = List.copyOf(calls);
   }

   void forEach(Consumer<CoverageCall> action) {
      calls.forEach(action);
   }
}
