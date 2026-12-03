package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.github.qa.foundry.app.shared.SharedContainers;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.Map;

/**
 * The contract sources of the HAR import tests (E2.17): the shared open
 * Microcks ({@link MicrocksHolder}), where API Pastry HAR 2.0, served on
 * {@code http://api-pastry.preprod.local:8080}, is imported once without
 * repository (a common API), so that the calls a HAR recorded to that host are
 * in the scope of every team space. A class of its own, so that the application
 * these tests start keeps only the traffic they import.
 */
public final class HarImportSources implements QuarkusTestResourceLifecycleManager {
   static final String PASTRY_CONTRACT = "reference/pastry-session-har/api-pastry-har.yaml";
   static final String SESSION = "reference/pastry-session-har/pastry-session.har";
   static final String SESSION_WITH_TOKEN = "reference/pastry-session-har/pastry-session-with-token.har";

   @Override
   public Map<String, String> start() {
      SharedMicrocks microcks = MicrocksHolder.microcks();
      SharedContainers.once("har-import.imported", () -> {
         try {
            microcks.importAsMainArtifact(ReferenceDatasets.path(PASTRY_CONTRACT).toFile());
         } catch (Exception e) {
            throw new IllegalStateException("import API Pastry HAR into Microcks", e);
         }
      });
      return Map.of("foundry.microcks.url", microcks.getHttpEndpoint());
   }

   @Override
   public void stop() {
      // The shared Microcks keeps running for the JVM; Ryuk removes it at exit.
   }
}
