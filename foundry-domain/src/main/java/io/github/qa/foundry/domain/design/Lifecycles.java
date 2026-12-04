package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The lifecycles {@code state.transitions v1} reads in a contract, in contract
 * order, and what it left (E3.5): the state fields past the bound
 * ({@code lifecycle}), the lifecycles whose examples were not all compared
 * ({@code pair}).
 */
public record Lifecycles(List<Lifecycle> lifecycles, WorkflowOmissions omissions) {
   public Lifecycles {
      lifecycles = List.copyOf(lifecycles);
   }

   /**
    * Their coverage in transitions, with the transitions the team declares (E3.5);
    * a declared transition no lifecycle takes is not possible.
    */
   public LifecycleCoverage coverage(DeclaredTransitions declared) {
      return lifecycles.stream().map(lifecycle -> lifecycle.coverage(declared.of(lifecycle, lifecycles)))
            .reduce(LifecycleCoverage.none(), LifecycleCoverage::plus);
   }
}
