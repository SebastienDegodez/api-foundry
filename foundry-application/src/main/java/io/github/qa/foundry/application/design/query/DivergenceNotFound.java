package io.github.qa.foundry.application.design.query;

/**
 * Refusal of a decision, a test proposal or a contract update on a divergence
 * the team space does not see now (E2.10, §11 Isolation): another team's API
 * answers the same, as a divergence that no longer shows. Names what was asked.
 */
public final class DivergenceNotFound extends RuntimeException {
   private final String divergence;

   public DivergenceNotFound(String divergence) {
      super("DivergenceNotFound");
      this.divergence = divergence;
   }

   public String divergence() {
      return divergence;
   }
}
