package io.github.qa.foundry.domain.proposal;

/**
 * How a line of a file changes between two texts (E5.3): kept, removed from the
 * current text, or added by the revised one; and how far each step moves in the
 * current and the revised lines.
 */
public enum LineChange {
   UNCHANGED(1, 1), REMOVED(1, 0), ADDED(0, 1);

   private final int currentStep;
   private final int revisedStep;

   LineChange(int currentStep, int revisedStep) {
      this.currentStep = currentStep;
      this.revisedStep = revisedStep;
   }

   int currentStep() {
      return currentStep;
   }

   int revisedStep() {
      return revisedStep;
   }
}
