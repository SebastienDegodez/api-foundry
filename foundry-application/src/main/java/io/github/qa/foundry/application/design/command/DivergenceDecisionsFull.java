package io.github.qa.foundry.application.design.command;

/**
 * Refusal of a divergence decision once the team space keeps as many as it may
 * (E2.10): its journal stays bounded. Names the limit.
 */
public final class DivergenceDecisionsFull extends RuntimeException {
   private final int limit;

   public DivergenceDecisionsFull(int limit) {
      super("DivergenceDecisionsFull");
      this.limit = limit;
   }

   public int limit() {
      return limit;
   }
}
