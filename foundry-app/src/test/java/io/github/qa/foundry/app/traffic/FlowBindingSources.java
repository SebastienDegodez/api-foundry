package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.app.shared.DecisionDirectories;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.shared.MicrocksImporters;
import io.github.qa.foundry.app.shared.SharedContainers;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.github.qa.foundry.app.traffic.OtlpExports.ServerCall;
import io.github.qa.foundry.app.traffic.OtlpExports.ServiceCalls;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;

/**
 * The contract sources of the flow binding tests (E2.4): a Microcks of their
 * own in a container (native image, started once per test JVM), where Order API
 * 1.3 (its importer reading payments/order-api, its APIMetadata labelled
 * {@code foundry-service-name: orders-svc}), Payment API 2.1 (imported without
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
   private static final Set<Integer> EXPORTED_TO = ConcurrentHashMap.newKeySet();
   static final String ORDER_IMPORTER = "https://raw.githubusercontent.com/payments/order-api/main/order-api.yaml";
   static final String SHOP_IMPORTER = "https://github.com/shop/shop-api/raw/main/shop-api-1.0.yaml";

   @Override
   public Map<String, String> start() {
      return Map.of("foundry.microcks.url", microcks().getHttpEndpoint(), "foundry.github.team-bindings",
            "binding-team=payments/*,shop-team=shop/*", "foundry.decisions.directory",
            DecisionDirectories.fresh("flow-binding"));
   }

   @Override
   public void stop() {
      // Kept running for the JVM; Ryuk removes it at exit.
   }

   /**
    * The flows binding-team's Collector exports, once per application started (its
    * receiver listens on a port of its own): orders-svc (2 reads of an order,
    * bound by its label), payment-api (bound by its name), checkout-svc (bound by
    * binding-team's mappings.yaml), basket-svc (its mapping names Shop API,
    * another team's: unmatched), loyalty-svc on the host loyalty.preprod.local
    * (unmatched) and a service of 304 characters (no flow).
    */
   static void exported(int port) {
      if (!EXPORTED_TO.add(port)) {
         return;
      }
      int status = OtlpExports.export(port, OtlpExports.BINDING_TOKEN,
            OtlpExports.export(List.of(
                  new ServiceCalls("orders-svc", "",
                        List.of(new ServerCall("GET", "/orders/A-1", 200, "{\"orderId\":\"A-1\",\"status\":\"PAID\"}"),
                              new ServerCall("GET", "/orders/A-2", 200, "{\"orderId\":\"A-2\",\"status\":\"PAID\"}"))),
                  new ServiceCalls("payment-api", "", List.of(new ServerCall("GET", "/payments/P-9", 200, "{}"))),
                  new ServiceCalls("checkout-svc", "", List.of(new ServerCall("GET", "/payments/P-10", 200, "{}"))),
                  new ServiceCalls("basket-svc", "", List.of(new ServerCall("POST", "/baskets", 201, "{}"))),
                  new ServiceCalls("loyalty-svc", "loyalty.preprod.local",
                        List.of(new ServerCall("GET", "/points/L-7", 200, "{}"),
                              new ServerCall("GET", "/points/L-8", 200, "{}"))),
                  new ServiceCalls("svc-" + "x".repeat(300), "",
                        List.of(new ServerCall("GET", "/orders/A-3", 200, "{}"))))))
            .statusCode();
      if (status != 200) {
         throw new IllegalStateException("the export was answered " + status);
      }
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
