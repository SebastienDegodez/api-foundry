package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;

/**
 * Refusal of two declared algorithms with the same identifier and version:
 * Foundry does not start (PRD §8).
 */
public final class DuplicateAlgorithm extends RuntimeException {
   private final AlgorithmRef algorithm;
   private final AlgorithmSource firstSource;
   private final AlgorithmSource secondSource;

   public DuplicateAlgorithm(AlgorithmRef algorithm, AlgorithmSource firstSource, AlgorithmSource secondSource) {
      super("DuplicateAlgorithm");
      this.algorithm = algorithm;
      this.firstSource = firstSource;
      this.secondSource = secondSource;
   }

   public AlgorithmRef algorithm() {
      return algorithm;
   }

   public AlgorithmSource firstSource() {
      return firstSource;
   }

   public AlgorithmSource secondSource() {
      return secondSource;
   }
}
