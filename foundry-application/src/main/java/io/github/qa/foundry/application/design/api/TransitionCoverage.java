package io.github.qa.foundry.application.design.api;

import java.util.List;

/**
 * Published read model: the transitions the examples of a contract describe
 * (covered) on those they describe or the team declares (possible), and the
 * declared ones left to describe (E3.5). Evolution rule: additions only.
 */
public record TransitionCoverage(int covered, int possible, List<MissingTransition> missing) {
   public TransitionCoverage {
      missing = List.copyOf(missing);
   }

   /** None covered on none possible. */
   public static TransitionCoverage none() {
      return new TransitionCoverage(0, 0, List.of());
   }

   /**
    * A transition left to describe: its state field ({@code status}), the state
    * before ({@code PENDING}) and after ({@code CANCELLED}).
    */
   public record MissingTransition(String field, String from, String to) {
   }
}
