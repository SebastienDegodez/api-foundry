package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.shared.MicrocksImporters;
import io.github.qa.foundry.app.shared.SharedContainers;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.Map;

/**
 * The contract sources of the flow binding tests (E2.4): a Microcks of their
 * own in a container (native image, started once per test JVM), where Order API
 * 1.3 (its importer reading payments/order-api, its APIMetadata labelled
 * {@code foundry.service-name: orders-svc}), Payment API 2.1 (imported without
 * repository: common) and Shop API 1.0 (its importer reading shop/shop-api) are
 * imported; and the administrator's bindings of {@code binding-team} to the
 * GitHub owner {@code payments}, whose repository GitHub, simulated by Microcks
 * ({@code GitHubSimulation}), answers with Order API 1.3 in
 * {@code openapi.yaml}, and of {@code shop-team} to {@code shop} (API ownership
 * rule).
 */
public final class FlowBindingSources implements QuarkusTestResourceLifecycleManager {
   static final String ORDER_CONTRACT = "reference/order-api-1.3-audit/order-api.yaml";
   static final String PAYMENT_CONTRACT = "reference/payment-api-2.1-audit/payment-api.yaml";
   static final String SHOP_CONTRACT = "reference/shop-api-1.0-ownership/shop-api-1.0.yaml";
   static final String ORDER_METADATA = "reference/order-api-1.3-flow-binding/order-api-metadata.yaml";
   static final String ORDER_IMPORTER = "https://raw.githubusercontent.com/payments/order-api/main/order-api.yaml";
   static final String SHOP_IMPORTER = "https://github.com/shop/shop-api/raw/main/shop-api-1.0.yaml";

   @Override
   public Map<String, String> start() {
      return Map.of("foundry.microcks.url", microcks().getHttpEndpoint(), "foundry.github.team-bindings",
            "binding-team=payments/*,shop-team=shop/*");
   }

   @Override
   public void stop() {
      // Kept running for the JVM; Ryuk removes it at exit.
   }

   static SharedMicrocks microcks() {
      SharedMicrocks microcks = SharedMicrocks.of("flow-binding", SharedMicrocks::nativeImage);
      SharedContainers.once("flow-binding.imported", () -> {
         try {
            microcks.importAsMainArtifact(ReferenceDatasets.path(ORDER_CONTRACT).toFile());
            microcks.importAsMainArtifact(ReferenceDatasets.path(PAYMENT_CONTRACT).toFile());
            microcks.importAsMainArtifact(ReferenceDatasets.path(SHOP_CONTRACT).toFile());
            microcks.importAsSecondaryArtifact(ReferenceDatasets.path(ORDER_METADATA).toFile());
            MicrocksImporters.declare(microcks.getHttpEndpoint(), ORDER_IMPORTER, "Order API", "1.3");
            MicrocksImporters.declare(microcks.getHttpEndpoint(), SHOP_IMPORTER, "Shop API", "1.0");
         } catch (Exception e) {
            throw new IllegalStateException("import the bound contracts into Microcks", e);
         }
      });
      return microcks;
   }
}
