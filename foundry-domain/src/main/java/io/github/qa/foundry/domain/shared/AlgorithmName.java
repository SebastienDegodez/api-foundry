package io.github.qa.foundry.domain.shared;

/**
 * The identifier of an algorithm without its version, as a team writes it in
 * its {@code disabledAlgorithms}: {@code boundary.values} (E1.12). Shared
 * kernel.
 */
public record AlgorithmName(String value) {
   public AlgorithmName {
      if (value == null || value.isBlank()) {
         throw new IllegalArgumentException("An algorithm name is not blank");
      }
      value = value.strip();
   }

   /** Whether this is the identifier of that algorithm, whatever its version. */
   public boolean names(AlgorithmRef reference) {
      return value.equals(reference.id());
   }
}
