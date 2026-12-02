package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.AlgorithmRef;

/** An algorithm as the declarations found it, with its source. */
public record DeclaredAlgorithm(DesignAlgorithm algorithm, AlgorithmSource source) {
   AlgorithmRef reference() {
      return algorithm.reference();
   }
}
