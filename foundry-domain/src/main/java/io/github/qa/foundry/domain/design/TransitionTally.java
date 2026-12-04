package io.github.qa.foundry.domain.design;

/**
 * The transitions covered, those the examples describe, on the transitions
 * possible, those they describe or the team declares (E3.5).
 */
public record TransitionTally(int covered, int possible) {
   static TransitionTally none() {
      return new TransitionTally(0, 0);
   }

   TransitionTally plus(TransitionTally other) {
      return new TransitionTally(covered + other.covered, possible + other.possible);
   }
}
