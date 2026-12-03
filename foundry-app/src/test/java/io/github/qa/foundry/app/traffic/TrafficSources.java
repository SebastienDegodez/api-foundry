package io.github.qa.foundry.app.traffic;

import io.github.microcks.testcontainers.MicrocksContainer;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.Map;

/**
 * The contracts the traffic tests match exchanges against (E2.3): API Pastry
 * 2.0 imported into the shared Microcks of the test JVM. No administrator binds
 * payments-team to a repository here: API Pastry is a common API, which every
 * team may change. Its own resource, so that the application these tests start
 * keeps only the traffic they send.
 */
public final class TrafficSources implements QuarkusTestResourceLifecycleManager {
   private static boolean imported;

   @Override
   public Map<String, String> start() {
      return Map.of("foundry.microcks.url", microcks().getHttpEndpoint());
   }

   @Override
   public void stop() {
      // Kept running for the JVM; Testcontainers removes it at exit.
   }

   static synchronized MicrocksContainer microcks() {
      MicrocksContainer microcks = MicrocksHolder.microcks();
      if (!imported) {
         try {
            microcks.importAsMainArtifact(ReferenceDatasets.path(ReferenceDatasets.PASTRY_CONTRACT).toFile());
         } catch (Exception e) {
            throw new IllegalStateException("import API Pastry 2.0 into Microcks", e);
         }
         imported = true;
      }
      return microcks;
   }
}
