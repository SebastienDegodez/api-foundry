package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;

/**
 * Refusal of two declared algorithms with the same identifier and version:
 * Foundry does not start (PRD §8).
 */
public final class DuplicateAlgorithm extends RuntimeException {
   private final AlgorithmRef algorithm;
   private final ConflictingSources sources;

   public DuplicateAlgorithm(AlgorithmRef algorithm, AlgorithmSource firstSource, AlgorithmSource secondSource) {
      super("DuplicateAlgorithm");
      this.algorithm = algorithm;
      this.sources = new ConflictingSources(firstSource, secondSource);
   }

   public AlgorithmRef algorithm() {
      return algorithm;
   }

   public AlgorithmSource firstSource() {
      return sources.first();
   }

   public AlgorithmSource secondSource() {
      return sources.second();
   }
}
