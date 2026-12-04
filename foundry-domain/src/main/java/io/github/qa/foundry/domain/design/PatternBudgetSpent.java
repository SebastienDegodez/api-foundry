package io.github.qa.foundry.domain.design;

/** A step pattern read more of a step than its budget allows. */
final class PatternBudgetSpent extends RuntimeException {
   private static final long serialVersionUID = 1L;

   PatternBudgetSpent() {
      super("A step pattern read past its budget", null, false, false);
   }
}
