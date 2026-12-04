package io.github.qa.foundry.domain.design;

/**
 * Refusal of a correction that does not keep the shape of the proposed pattern,
 * or that names a parameter generically ({@code {param1}}) (E2.8, E2.12). Names
 * both patterns.
 */
public final class PathCorrectionInvalid extends RuntimeException {
   private final String proposed;
   private final String corrected;

   public PathCorrectionInvalid(String proposed, String corrected) {
      super("PathCorrectionInvalid");
      this.proposed = proposed;
      this.corrected = corrected;
   }

   public String proposed() {
      return proposed;
   }

   public String corrected() {
      return corrected;
   }
}
