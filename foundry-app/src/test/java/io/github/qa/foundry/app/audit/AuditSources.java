package io.github.qa.foundry.app.audit;

import io.github.microcks.testcontainers.MicrocksContainer;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.Map;
import org.testcontainers.utility.DockerImageName;

/**
 * The contract sources of the audit tests (PRD §11 Tests): a Microcks of their
 * own in a container, where Order API 1.3 (four defects) and Payment API 2.1
 * (none) are imported, so that no other test's import changes what the audit
 * finds; and the administrator's binding of {@code audit-team} to the GitHub
 * owner {@code payments}, whose repository GitHub, simulated by Microcks
 * ({@code GitHubSimulation}), answers.
 */
public final class AuditSources implements QuarkusTestResourceLifecycleManager {
   static final String ORDER_CONTRACT = "reference/order-api-1.3-audit/order-api.yaml";
   static final String PAYMENT_CONTRACT = "reference/payment-api-2.1-audit/payment-api.yaml";
   private static final MicrocksContainer MICROCKS = new MicrocksContainer(
         DockerImageName.parse("quay.io/microcks/microcks-uber:1.16.0-native"));
   private static boolean imported;

   @Override
   public Map<String, String> start() {
      return Map.of("foundry.microcks.url", microcks().getHttpEndpoint(), "foundry.github.team-bindings",
            "audit-team=payments/*");
   }

   @Override
   public void stop() {
      // Kept running for the JVM; Testcontainers removes it at exit.
   }

   static synchronized MicrocksContainer microcks() {
      if (!MICROCKS.isRunning()) {
         MICROCKS.start();
      }
      if (!imported) {
         try {
            MICROCKS.importAsMainArtifact(ReferenceDatasets.path(ORDER_CONTRACT).toFile());
            MICROCKS.importAsMainArtifact(ReferenceDatasets.path(PAYMENT_CONTRACT).toFile());
         } catch (Exception e) {
            throw new IllegalStateException("import the audited contracts into Microcks", e);
         }
         imported = true;
      }
      return MICROCKS;
   }

   static void pause() {
      MICROCKS.getDockerClient().pauseContainerCmd(MICROCKS.getContainerId()).exec();
   }

   static void resume() {
      MICROCKS.getDockerClient().unpauseContainerCmd(MICROCKS.getContainerId()).exec();
   }
}
