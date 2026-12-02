package io.github.qa.foundry.domain.proposal;

/**
 * Refusal of a correction whose path the item's example cannot follow (E5.1):
 * through a value that holds no member, or past the end of a list. Nothing
 * changes, nothing is journaled.
 */
public final class CorrectedPathNotWritable extends RuntimeException {
   private final String path;

   public CorrectedPathNotWritable(String path) {
      super("CorrectedPathNotWritable");
      this.path = path;
   }

   /** The path the correction named. */
   public String path() {
      return path;
   }
}
