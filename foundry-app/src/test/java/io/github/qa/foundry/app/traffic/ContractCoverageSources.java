package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.shared.SharedContainers;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.github.qa.foundry.app.traffic.OtlpExports.BodyCall;
import io.quarkus.test.common.QuarkusTestResourceLifecycleManager;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;
import java.util.stream.IntStream;

/**
 * The contract and traffic of the coverage tests (E2.18): a Microcks of their
 * own in a container (native image, started once per test JVM) where Order API
 * 1.3 is imported without repository, hence common, with {@code GET /orders}
 * (its query parameter {@code status}), {@code GET /orders/{orderId}} and
 * {@code DELETE /orders/{orderId}}; a decisions directory of its own, so that
 * no path decision of another test applies. coverage-team's Collector exports,
 * once per application started, the service order-api, bound to Order API by
 * its name: 5 lists {@code GET /orders} (3 with {@code size}, one with a token
 * {@code access_token} and a name {@code sk_live_51HxZq} in its query), 2 reads
 * of {@code /orders/A-1}, 2 reads of {@code /orders/A-1/history} and one of a
 * path whose escape is broken; and the unmatched service basket-svc, one read
 * of {@code /baskets/B-1}. Nobody cancels an order.
 */
public final class ContractCoverageSources implements QuarkusTestResourceLifecycleManager {
   static final String COVERAGE_TOKEN = "fdy_c0v3r4g3c0v3r4g3c0v3r";
   static final String CONTRACT = "reference/order-api-1.3-coverage/order-api.yaml";
   private static final Set<Integer> EXPORTED_TO = ConcurrentHashMap.newKeySet();

   @Override
   public Map<String, String> start() {
      try {
         return Map.of("foundry.microcks.url", microcks().getHttpEndpoint(), "foundry.decisions.directory",
               Files.createTempDirectory(Path.of("target"), "contract-coverage").toString());
      } catch (IOException e) {
         throw new UncheckedIOException("create the decisions directory of the coverage tests", e);
      }
   }

   @Override
   public void stop() {
      // Kept running for the JVM; Ryuk removes it at exit.
   }

   static void exported(int port) {
      if (!EXPORTED_TO.add(port)) {
         return;
      }
      List<BodyCall> calls = new ArrayList<>(IntStream.range(0, 3)
            .mapToObj(index -> new BodyCall("GET", "/orders", "status=PAID&size=20", "", 200, "[]")).toList());
      calls.add(new BodyCall("GET", "/orders", "status=SHIPPED", "", 200, "[]"));
      calls.add(new BodyCall("GET", "/orders", "access_token=abc&sk_live_51HxZq=1", "", 200, "[]"));
      calls.add(new BodyCall("GET", "/orders/A-1", "", "", 200, "{\"orderId\":\"A-1\",\"status\":\"PAID\"}"));
      calls.add(new BodyCall("GET", "/orders/A-1", "", "", 200, "{\"orderId\":\"A-1\",\"status\":\"PAID\"}"));
      calls.add(new BodyCall("GET", "/orders/A-1/history", "", "", 200, "[]"));
      calls.add(new BodyCall("GET", "/orders/A-1/history", "", "", 200, "[]"));
      calls.add(new BodyCall("GET", "/orders/%E0%A4%A/history", "%zz=%", "", 200, "[]"));
      exportOrFail(port, OtlpExports.exportBodies("order-api", calls));
      exportOrFail(port,
            OtlpExports.exportBodies("basket-svc", List.of(new BodyCall("GET", "/baskets/B-1", "", "", 200, "{}"))));
   }

   private static void exportOrFail(int port, byte[] export) {
      int status = OtlpExports.export(port, COVERAGE_TOKEN, export).statusCode();
      if (status != 200) {
         throw new IllegalStateException("the export was answered " + status);
      }
   }

   static SharedMicrocks microcks() {
      SharedMicrocks microcks = SharedMicrocks.of("contract-coverage", SharedMicrocks::nativeImage);
      SharedContainers.once("contract-coverage.imported", () -> {
         try {
            microcks.importAsMainArtifact(ReferenceDatasets.path(CONTRACT).toFile());
         } catch (Exception e) {
            throw new IllegalStateException("import the measured contract into Microcks", e);
         }
      });
      return microcks;
   }
}
