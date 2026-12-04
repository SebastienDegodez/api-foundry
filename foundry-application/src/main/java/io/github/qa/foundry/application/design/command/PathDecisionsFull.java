package io.github.qa.foundry.application.design.command;

/**
 * Refusal of a path decision once the team space keeps as many as it may
 * (E2.12): its journal stays bounded. Names the limit.
 */
public final class PathDecisionsFull extends RuntimeException {
   private final int limit;

   public PathDecisionsFull(int limit) {
      super("PathDecisionsFull");
      this.limit = limit;
   }

   public int limit() {
      return limit;
   }
}
