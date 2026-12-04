package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The lifecycle of a resource in a contract (E3.5, §8): its state field and
 * what its examples describe.
 */
public record Lifecycle(StateField field, LifecycleGraph graph) {
   /**
    * Its coverage, with the declared transitions that belong to it: possible, the
    * described and the declared pairs of states, each once; covered, the described
    * ones; missing, the declared ones no example describes.
    */
   LifecycleCoverage coverage(List<DeclaredTransition> declared) {
      List<StateTransition> described = graph.transitions().pairs();
      List<DeclaredTransition> missing = declared.stream()
            .filter(transition -> !described.contains(transition.transition())).distinct().toList();
      return new LifecycleCoverage(new TransitionTally(described.size(), described.size() + missing.size()), missing);
   }
}
