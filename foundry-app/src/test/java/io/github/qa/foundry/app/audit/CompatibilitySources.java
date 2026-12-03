package io.github.qa.foundry.app.audit;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.microcks.testcontainers.MicrocksContainer;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.Map;
import org.testcontainers.utility.DockerImageName;

/**
 * The contract source of the compatibility journey (E1.14, PRD §11 Tests): a
 * Microcks of its own in a container, where Shipping API 1.3.0 is imported. Its
 * shipping address points to a schema that does not exist; the one its audit
 * corrects it to requires a street and a city, so the correction breaks the
 * clients that send another address. No repository is bound to
 * {@code audit-team} (deny by default): Foundry reads Microcks only.
 */
public final class CompatibilitySources implements QuarkusTestResourceLifecycleManager {
   static final String SHIPPING_CONTRACT = "reference/shipping-api-1.3.0-compatibility/shipping-api.yaml";
   private static final MicrocksContainer MICROCKS = new MicrocksContainer(
         DockerImageName.parse("quay.io/microcks/microcks-uber:1.16.0-native"));

   @Override
   public Map<String, String> start() {
      if (!MICROCKS.isRunning()) {
         MICROCKS.start();
         try {
            MICROCKS.importAsMainArtifact(ReferenceDatasets.path(SHIPPING_CONTRACT).toFile());
         } catch (Exception e) {
            throw new IllegalStateException("import the contract of the compatibility journey into Microcks", e);
         }
      }
      return Map.of("foundry.microcks.url", MICROCKS.getHttpEndpoint(), "foundry.github.team-bindings", "");
   }

   @Override
   public void stop() {
      // Kept running for the JVM; Testcontainers removes it at exit.
   }
}
