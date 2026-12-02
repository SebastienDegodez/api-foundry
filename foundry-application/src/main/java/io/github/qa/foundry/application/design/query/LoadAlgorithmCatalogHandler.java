package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.AlgorithmDeclarations;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;

/**
 * Handles {@link LoadAlgorithmCatalog}: builds the catalogue of the declared
 * algorithms, refused with {@code DuplicateAlgorithm} when two share an
 * identifier and a version (PRD §8).
 */
public final class LoadAlgorithmCatalogHandler {
   private final AlgorithmDeclarations declarations;

   public LoadAlgorithmCatalogHandler(AlgorithmDeclarations declarations) {
      this.declarations = declarations;
   }

   public AlgorithmCatalog handle(LoadAlgorithmCatalog query) {
      return AlgorithmCatalog.of(declarations.declared());
   }
}
