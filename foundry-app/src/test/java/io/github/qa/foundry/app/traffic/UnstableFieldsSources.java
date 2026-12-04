package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.github.qa.foundry.app.shared.SharedContainers;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.Map;

/**
 * The contract source of the unstable and masked fields tests (E2.14, E2.15):
 * the shared open Microcks ({@link MicrocksHolder}), where Payments API 1.0 is
 * imported once without repository (a common API), so that the reads of a
 * payment payments-team exports match it, and so that the examples file Foundry
 * proposes can be imported next to it. A class of its own, so that the
 * application these tests start keeps only the traffic they send.
 */
public final class UnstableFieldsSources implements QuarkusTestResourceLifecycleManager {
   static final String PAYMENTS_CONTRACT = "reference/payments-api-1.0-traffic/payments-api-1.0.yaml";

   @Override
   public Map<String, String> start() {
      SharedMicrocks microcks = MicrocksHolder.microcks();
      SharedContainers.once("unstable-fields.imported", () -> {
         try {
            microcks.importAsMainArtifact(ReferenceDatasets.path(PAYMENTS_CONTRACT).toFile());
         } catch (Exception e) {
            throw new IllegalStateException("import Payments API into Microcks", e);
         }
      });
      return Map.of("foundry.microcks.url", microcks.getHttpEndpoint());
   }

   @Override
   public void stop() {
      // The shared Microcks keeps running for the JVM; Ryuk removes it at exit.
   }
}
