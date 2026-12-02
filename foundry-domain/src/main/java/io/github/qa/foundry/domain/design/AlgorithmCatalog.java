package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The versioned algorithms Foundry runs, built once at start-up (E1.12, PRD
 * §8).
 */
public final class AlgorithmCatalog {
   public static AlgorithmCatalog of(List<DeclaredAlgorithm> declared) {
      return new AlgorithmCatalog();
   }
}
