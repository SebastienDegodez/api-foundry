package io.github.qa.foundry.app.audit;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.shared.SharedContainers;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.Map;

/**
 * The contract sources of the audit tests (PRD §11 Tests): a Microcks of their
 * own in a container (native image, started once per test JVM and shared by the
 * audit tests only), where Order API 1.3 (four defects) and Payment API 2.1
 * (none) are imported, so that no other test's import changes what the audit
 * finds, and pausing it leaves the simulated GitHub answering; and the
 * administrator's binding of {@code audit-team} to the GitHub owner
 * {@code payments}, whose repository GitHub, simulated by Microcks
 * ({@code GitHubSimulation}), answers.
 */
public final class AuditSources implements QuarkusTestResourceLifecycleManager {
   static final String ORDER_CONTRACT = "reference/order-api-1.3-audit/order-api.yaml";
   static final String PAYMENT_CONTRACT = "reference/payment-api-2.1-audit/payment-api.yaml";

   @Override
   public Map<String, String> start() {
      return Map.of("foundry.microcks.url", microcks().getHttpEndpoint(), "foundry.github.team-bindings",
            "audit-team=payments/*");
   }

   @Override
   public void stop() {
      // Kept running for the JVM; Ryuk removes it at exit.
   }

   static SharedMicrocks microcks() {
      SharedMicrocks microcks = SharedMicrocks.of("audit", SharedMicrocks::nativeImage);
      SharedContainers.once("audit.imported", () -> {
         try {
            microcks.importAsMainArtifact(ReferenceDatasets.path(ORDER_CONTRACT).toFile());
            microcks.importAsMainArtifact(ReferenceDatasets.path(PAYMENT_CONTRACT).toFile());
         } catch (Exception e) {
            throw new IllegalStateException("import the audited contracts into Microcks", e);
         }
      });
      return microcks;
   }

   static void pause() {
      microcks().pause();
   }

   static void resume() {
      microcks().resume();
   }
}
