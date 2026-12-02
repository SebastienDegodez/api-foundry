package io.github.qa.foundry.application.feature.boundariespartitions;

import io.github.qa.foundry.application.design.port.AlgorithmDeclarations;
import io.github.qa.foundry.domain.design.AlgorithmSource;
import io.github.qa.foundry.domain.design.DeclaredAlgorithm;
import io.github.qa.foundry.domain.design.DesignAlgorithm;
import java.util.List;
import java.util.ServiceLoader;

/**
 * Double of the algorithm declarations for the generation scenarios: the
 * algorithms the core declares in {@code META-INF/services}, as Foundry finds
 * them at start-up. The infrastructure adapter that does it in production is
 * proven by its own integration test.
 */
final class ClasspathAlgorithmDeclarations implements AlgorithmDeclarations {
   @Override
   public List<DeclaredAlgorithm> declared() {
      return ServiceLoader.load(DesignAlgorithm.class).stream()
            .map(provider -> new DeclaredAlgorithm(provider.get(), new AlgorithmSource(provider.type().getName())))
            .toList();
   }
}
