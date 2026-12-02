package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;

/**
 * Where a value came from (E1.8): its rank in PRD §9 and its source as text,
 * {@code contract} or the versioned algorithm that generated it
 * ({@code generators.format v1}, E1.12).
 */
public record ValueOrigin(ValueRank rank, String source) {
   private static final ValueOrigin CONTRACT = new ValueOrigin(ValueRank.CONTRACT, "contract");

   /** A value the contract declares. */
   public static ValueOrigin contract() {
      return CONTRACT;
   }

   /** A value a deterministic generator of rank 5 produced. */
   public static ValueOrigin generatedBy(AlgorithmRef algorithm) {
      return new ValueOrigin(ValueRank.GENERATORS, algorithm.text());
   }
}
