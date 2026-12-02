package io.github.qa.foundry.domain.shared;

/**
 * The seed of a team's generations, as written in its configuration (E1.7).
 * Shared kernel: Team context reads it, Test design's generators draw from it.
 */
public record Seed(String value) {
   public Seed {
      if (value == null || value.isBlank()) {
         throw new IllegalArgumentException("A seed is not blank");
      }
   }
}
