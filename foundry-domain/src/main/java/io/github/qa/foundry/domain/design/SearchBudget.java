package io.github.qa.foundry.domain.design;

/**
 * How many steps a bounded search may still take (E3.5): each step spends one,
 * and a search stops where none is left; whether a step was refused is
 * reported, never an error.
 */
final class SearchBudget {
   private int left;
   private boolean refused;

   SearchBudget(int steps) {
      this.left = steps;
   }

   /** Whether one more step may be taken; it is spent when it may. */
   boolean spend() {
      boolean available = left > 0;
      left = Math.max(0, left - 1);
      refused = refused || !available;
      return available;
   }

   /** Whether a step was refused: the search stopped on its bound. */
   boolean exhausted() {
      return refused;
   }
}
