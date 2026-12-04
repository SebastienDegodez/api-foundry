package io.github.qa.foundry.domain.design;

/**
 * Whether the trace id correlates a call that carries no correlation header
 * (§14 H9).
 */
public enum TraceFallback {
   ON, OFF;

   public static TraceFallback of(boolean on) {
      return on ? ON : OFF;
   }
}
