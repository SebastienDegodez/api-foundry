package io.github.qa.foundry.domain.design;

import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;

/**
 * The transitions the examples of one lifecycle describe, in the order they
 * were found, each pair of states once: the first operation found makes it
 * (E3.5).
 */
public record DescribedTransitions(List<DescribedTransition> transitions) {
   public DescribedTransitions {
      Map<StateTransition, DescribedTransition> distinct = new LinkedHashMap<>();
      transitions.forEach(described -> distinct.putIfAbsent(described.transition(), described));
      transitions = List.copyOf(distinct.values());
   }

   /** Those that leave that state, in order. */
   List<DescribedTransition> leaving(String state) {
      return transitions.stream().filter(described -> described.transition().from().equals(state)).toList();
   }

   /** The pairs of states they describe. */
   List<StateTransition> pairs() {
      return transitions.stream().map(DescribedTransition::transition).toList();
   }

}
