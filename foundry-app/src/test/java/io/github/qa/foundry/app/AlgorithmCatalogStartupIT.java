package io.github.qa.foundry.app;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertInstanceOf;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.domain.design.DuplicateAlgorithm;
import io.github.qa.foundry.domain.shared.AlgorithmRef;
import io.github.qa.foundry.infrastructure.plugin.ServiceLoaderAlgorithmDeclarations;
import java.io.IOException;
import java.net.URL;
import java.net.URLClassLoader;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * S4_Foundry refuse de démarrer avec deux algorithmes identiques — AC-04, at
 * the composition root: the real {@code ServiceLoader} declarations and the
 * start-up message from the message files. A witness plugin is declared in
 * {@code src/test/resources/witness-plugin/META-INF/services}, a folder only
 * the witness class loader reads.
 */
class AlgorithmCatalogStartupIT {
   private static final String BUILT_IN_PARTITIONS = "io.github.qa.foundry.domain.design.EquivalencePartitionsV1";

   @Test
   void theCatalogueHoldsTheBuiltInAlgorithmsDeclaredInTheCore() {
      List<AlgorithmRef> algorithms = new FoundryApp().algorithmCatalog(new ServiceLoaderAlgorithmDeclarations())
            .algorithms();

      assertEquals(List.of(new AlgorithmRef("boundary.values", 1), new AlgorithmRef("equivalence.partitions", 1)),
            algorithms);
   }

   // S4_Foundry refuse de démarrer avec deux algorithmes identiques
   @Test
   void S4_aPluginRedeclaringEquivalencePartitionsV1StopsTheStartNamingBothSources() throws IOException {
      URL witness = AlgorithmCatalogStartupIT.class.getClassLoader().getResource("witness-plugin/");
      try (URLClassLoader withWitness = new URLClassLoader(new URL[]{witness},
            AlgorithmCatalogStartupIT.class.getClassLoader())) {
         IllegalStateException refusal = assertThrows(IllegalStateException.class,
               () -> new FoundryApp().algorithmCatalog(new ServiceLoaderAlgorithmDeclarations(withWitness)));

         assertInstanceOf(DuplicateAlgorithm.class, refusal.getCause());
         assertEquals("two algorithms declare equivalence.partitions v1: " + BUILT_IN_PARTITIONS + " and "
               + WitnessPartitions.class.getName() + "; Foundry does not start", refusal.getMessage());
      }
   }
}
