package io.github.qa.foundry.app.audit;

import io.github.qa.foundry.app.shared.DecisionDirectories;
import io.github.microcks.testcontainers.MicrocksContainer;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.Map;

/**
 * The contract source of the compatibility journey (E1.14, PRD §11 Tests): a
 * Microcks of its own (native image, memory capped), where Shipping API 1.3.0
 * is imported, so that no other test's import changes what its audit finds, and
 * that the shared audit Microcks keeps its own contracts. Its shipping address
 * points to a schema that does not exist; the one its audit corrects it to
 * requires a street and a city, so the correction breaks the clients that send
 * another address. No repository is bound to {@code audit-team} (deny by
 * default): Foundry reads Microcks only. The container is stopped with the test
 * class (CONTRIBUTING.md, Containers shared by the integration tests).
 */
public final class CompatibilitySources implements QuarkusTestResourceLifecycleManager {
   static final String SHIPPING_CONTRACT = "reference/shipping-api-1.3.0-compatibility/shipping-api.yaml";

   private MicrocksContainer microcks;

   @Override
   public Map<String, String> start() {
      microcks = SharedMicrocks.nativeImage();
      microcks.start();
      try {
         microcks.importAsMainArtifact(ReferenceDatasets.path(SHIPPING_CONTRACT).toFile());
      } catch (Exception e) {
         throw new IllegalStateException("import the contract of the compatibility journey into Microcks", e);
      }
      return Map.of("foundry.microcks.url", microcks.getHttpEndpoint(), "foundry.github.team-bindings", "",
            "foundry.decisions.directory", DecisionDirectories.fresh("compatibility"));
   }

   @Override
   public void stop() {
      if (microcks != null) {
         microcks.stop();
      }
   }
}
