package io.github.qa.foundry.application.teamcontext.api;

import java.util.List;

/**
 * Published read model: the transitions a team space declares (E3.5), in file
 * order. Evolution rule: additions only.
 */
public record TeamTransitions(List<TeamTransitionView> transitions) {
   public TeamTransitions {
      transitions = List.copyOf(transitions);
   }

   /**
    * One declared transition: the state field ({@code status}), the state before
    * ({@code PENDING}) and after ({@code CANCELLED}).
    */
   public record TeamTransitionView(String field, String from, String to) {
   }
}
