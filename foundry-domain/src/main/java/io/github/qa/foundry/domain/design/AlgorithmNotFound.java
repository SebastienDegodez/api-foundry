package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;

/** Refusal of a technique whose algorithm no declaration provides. */
public final class AlgorithmNotFound extends RuntimeException {
   private final AlgorithmRef algorithm;

   public AlgorithmNotFound(AlgorithmRef algorithm) {
      super("AlgorithmNotFound");
      this.algorithm = algorithm;
   }

   public AlgorithmRef algorithm() {
      return algorithm;
   }
}
