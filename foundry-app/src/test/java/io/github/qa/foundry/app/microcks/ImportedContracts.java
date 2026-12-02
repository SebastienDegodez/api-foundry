package io.github.qa.foundry.app.microcks;

import io.github.microcks.testcontainers.MicrocksContainer;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.shared.MicrocksHolder;

/**
 * The contracts the Microcks tests import into the shared containerised
 * Microcks ({@link MicrocksHolder}), each once per test JVM: Order API 1.3 with
 * its six operations, and API Pastry 2.0.
 */
final class ImportedContracts {
   static final String ORDER_CONTRACT = "reference/order-api-1.3-microcks/order-api-1.3.yaml";
   static final String PASTRY_CONTRACT = ReferenceDatasets.PASTRY_CONTRACT;
   private static boolean imported;

   private ImportedContracts() {
   }

   /** The shared Microcks, with both contracts imported. */
   static synchronized MicrocksContainer microcks() {
      MicrocksContainer microcks = MicrocksHolder.microcks();
      if (!imported) {
         try {
            microcks.importAsMainArtifact(ReferenceDatasets.path(ORDER_CONTRACT).toFile());
            microcks.importAsMainArtifact(ReferenceDatasets.path(PASTRY_CONTRACT).toFile());
         } catch (Exception e) {
            throw new IllegalStateException("import into Microcks", e);
         }
         imported = true;
      }
      return microcks;
   }
}
