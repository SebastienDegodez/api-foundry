package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.AlgorithmDeclarations;
import io.github.qa.foundry.domain.design.AlgorithmCatalog;
import java.util.List;

/**
 * Handles {@link LoadAlgorithmCatalog}: builds the catalogue of the declared
 * algorithms.
 */
public final class LoadAlgorithmCatalogHandler {
   private final AlgorithmDeclarations declarations;

   public LoadAlgorithmCatalogHandler(AlgorithmDeclarations declarations) {
      this.declarations = declarations;
   }

   public AlgorithmCatalog handle(LoadAlgorithmCatalog query) {
      return AlgorithmCatalog.of(List.of());
   }
}
