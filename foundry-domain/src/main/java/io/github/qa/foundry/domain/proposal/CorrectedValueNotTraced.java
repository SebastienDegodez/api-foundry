package io.github.qa.foundry.domain.proposal;

/**
 * Refusal of a correction whose path names no value the item traces (P-I8,
 * E5.1): nothing changes, nothing is journaled.
 */
public final class CorrectedValueNotTraced extends RuntimeException {
   private final String path;

   public CorrectedValueNotTraced(String path) {
      super("CorrectedValueNotTraced");
      this.path = path;
   }

   /** The path the correction named. */
   public String path() {
      return path;
   }
}
