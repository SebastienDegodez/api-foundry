package io.github.qa.foundry.infrastructure.plugin;

import io.github.qa.foundry.application.design.port.AlgorithmDeclarations;
import io.github.qa.foundry.domain.design.AlgorithmSource;
import io.github.qa.foundry.domain.design.DeclaredAlgorithm;
import io.github.qa.foundry.domain.design.DesignAlgorithm;
import java.util.List;
import java.util.ServiceLoader;

/**
 * The algorithms declared explicitly in {@code META-INF/services} of a class
 * loader, found with {@link ServiceLoader}: no class-path scan, so the native
 * image registers them at build time. The source of each is its provider class
 * name.
 */
public final class ServiceLoaderAlgorithmDeclarations implements AlgorithmDeclarations {
   private final ClassLoader classLoader;

   /** The declarations of Foundry's own class path. */
   public ServiceLoaderAlgorithmDeclarations() {
      this(ServiceLoaderAlgorithmDeclarations.class.getClassLoader());
   }

   public ServiceLoaderAlgorithmDeclarations(ClassLoader classLoader) {
      this.classLoader = classLoader;
   }

   @Override
   public List<DeclaredAlgorithm> declared() {
      return ServiceLoader.load(DesignAlgorithm.class, classLoader).stream()
            .map(provider -> new DeclaredAlgorithm(provider.get(), new AlgorithmSource(provider.type().getName())))
            .toList();
   }
}
