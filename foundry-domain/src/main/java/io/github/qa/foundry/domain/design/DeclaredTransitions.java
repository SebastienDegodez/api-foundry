package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;

/**
 * The transitions a team declares, in file order (E3.5, §14). Each belongs to
 * the first lifecycle of its field name that enumerates its {@code from} state,
 * else its {@code to} state; one no lifecycle takes is none of theirs.
 */
public record DeclaredTransitions(List<DeclaredTransition> transitions) {
   public DeclaredTransitions {
      transitions = List.copyOf(transitions);
   }

   public static DeclaredTransitions none() {
      return new DeclaredTransitions(List.of());
   }

   /** Those that belong to that lifecycle, among all of them. */
   List<DeclaredTransition> of(Lifecycle lifecycle, List<Lifecycle> lifecycles) {
      return transitions.stream().filter(declared -> owner(declared, lifecycles).filter(lifecycle::equals).isPresent())
            .toList();
   }

   private static Optional<Lifecycle> owner(DeclaredTransition declared, List<Lifecycle> lifecycles) {
      List<Lifecycle> named = lifecycles.stream().filter(lifecycle -> lifecycle.field().name().equals(declared.field()))
            .toList();
      return named.stream().filter(lifecycle -> lifecycle.field().enumerates(declared.transition().from())).findFirst()
            .or(() -> named.stream().filter(lifecycle -> lifecycle.field().enumerates(declared.transition().to()))
                  .findFirst());
   }
}
