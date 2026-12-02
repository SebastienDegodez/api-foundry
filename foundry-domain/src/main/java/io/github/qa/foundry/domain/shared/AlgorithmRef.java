package io.github.qa.foundry.domain.shared;

/**
 * A versioned algorithm of the catalogue, written {@code boundary.values v1}
 * (E1.12, PRD §8): an identifier and a version from 1.
 */
public record AlgorithmRef(String id, int version) {
   public AlgorithmRef {
      if (id.isBlank()) {
         throw new IllegalArgumentException("An algorithm needs an identifier");
      }
      if (version < 1) {
         throw new IllegalArgumentException("An algorithm version starts at 1: " + version);
      }
   }

   /** The reference as the PRD writes it: {@code boundary.values v1}. */
   public String text() {
      return id + " v" + version;
   }
}
