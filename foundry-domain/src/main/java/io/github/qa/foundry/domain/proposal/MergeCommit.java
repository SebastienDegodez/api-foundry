package io.github.qa.foundry.domain.proposal;

/**
 * A commit a forge names: the head a merge expects, or the commit a merge made
 * (E4.3); never blank.
 */
public record MergeCommit(String value) {
   public MergeCommit {
      if (value == null || value.isBlank()) {
         throw new IllegalArgumentException("A commit has an identifier");
      }
   }
}
