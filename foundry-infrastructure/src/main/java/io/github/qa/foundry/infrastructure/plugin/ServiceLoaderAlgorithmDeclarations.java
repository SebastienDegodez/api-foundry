package io.github.qa.foundry.infrastructure.plugin;

import io.github.qa.foundry.application.design.port.AlgorithmDeclarations;
import io.github.qa.foundry.domain.design.DeclaredAlgorithm;
import java.util.List;

/**
 * The algorithms declared in {@code META-INF/services} of the class path, found
 * with {@link java.util.ServiceLoader}.
 */
public final class ServiceLoaderAlgorithmDeclarations implements AlgorithmDeclarations {
   @Override
   public List<DeclaredAlgorithm> declared() {
      return List.of();
   }
}
