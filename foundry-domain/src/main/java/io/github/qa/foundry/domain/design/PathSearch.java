package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.stream.Stream;

/**
 * Finds the paths of a lifecycle (E3.5): from each start, the described
 * transitions in their order, a state never visited twice, until no transition
 * leads to a state not yet visited; a path follows at least one transition. At
 * most {@value #MOST_PATHS} paths, {@value #MOST_TRANSITIONS} transitions a
 * path and {@value #MOST_STEPS} transitions tried in all; when a bound stops
 * the search, {@code path} is counted 1.
 */
final class PathSearch {
   static final int MOST_PATHS = 20;
   static final int MOST_TRANSITIONS = 19;
   static final int MOST_STEPS = 1_000;
   private static final String PATH = "path";

   private final DescribedTransitions transitions;
   private final SearchBudget budget = new SearchBudget(MOST_STEPS);

   PathSearch(DescribedTransitions transitions) {
      this.transitions = transitions;
   }

   LifecyclePaths from(LifecycleStarts starts) {
      List<LifecyclePath> found = starts.starts().stream().map(LifecyclePath::from).flatMap(this::extended)
            .limit(MOST_PATHS + 1L).toList();
      boolean bounded = found.size() > MOST_PATHS || budget.exhausted() || found.stream().anyMatch(this::cut);
      return new LifecyclePaths(found.stream().limit(MOST_PATHS).toList(), new WorkflowOmission(PATH, bounded ? 1 : 0));
   }

   private Stream<LifecyclePath> extended(LifecyclePath path) {
      List<DescribedTransition> next = open(path).stream()
            .filter(transition -> path.transitions().size() < MOST_TRANSITIONS).filter(transition -> budget.spend())
            .toList();
      return Stream.concat(Stream.of(path).filter(ended -> next.isEmpty()).filter(LifecyclePath::moves),
            next.stream().flatMap(transition -> extended(path.then(transition))));
   }

   /** The transitions that leave where it ends to a state it does not visit. */
   private List<DescribedTransition> open(LifecyclePath path) {
      return transitions.leaving(path.end()).stream().filter(transition -> !path.visits(transition.transition().to()))
            .toList();
   }

   /** Whether the bound on its transitions stopped it before its end. */
   private boolean cut(LifecyclePath path) {
      return path.transitions().size() == MOST_TRANSITIONS && !open(path).isEmpty();
   }
}
