package io.github.qa.foundry.domain.proposal;

/**
 * The person who decides on an item, as the entry point knows them: the name of
 * the signed-in user, never blank (E1.13).
 */
public record Reviewer(String name) {
   public Reviewer {
      if (name == null || name.isBlank()) {
         throw new IllegalArgumentException("A reviewer has a name");
      }
   }
}
