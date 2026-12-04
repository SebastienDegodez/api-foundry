package io.github.qa.foundry.app.traffic;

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
 * The traffic of the contract-from-traffic tests (E2.4): orders-team, whose
 * Order API has no contract, no Microcks and no repository; a decisions
 * directory of its own, so that the application these tests start reads only
 * the path decisions they take. Its Collector exports, once per application
 * started, the service orders-svc: 40 creations {@code POST /orders} (every
 * {@code customer.id}, 37 {@code customer.email}, {@code quantity} a number 38
 * times and a text twice, the masked {@code ***} as payment holder twice), 3
 * reads ({@code /orders/C-1042}, {@code /orders/C-1099},
 * {@code /orders/history}) and 3 hostile creations (a truncated body, an
 * exponent no number holds, an {@code api_key} and a bare {@code sk_live_abc}
 * in the query, a password and a map keyed by a key, an email, a date and an
 * id); every call carries Inès' bearer token, as the export helper writes it.
 */
public final class ContractFromTrafficSources implements QuarkusTestResourceLifecycleManager {
   static final String FLOW = "orders-svc";
   static final String PASSWORD = "Sup3rS3cret!";
   static final String KEY = "AKIAIOSFODNN7EXAMPLE";
   private static final Set<Integer> EXPORTED_TO = ConcurrentHashMap.newKeySet();

   @Override
   public Map<String, String> start() {
      try {
         return Map.of("foundry.decisions.directory",
               Files.createTempDirectory(Path.of("target"), "contract-from-traffic").toString());
      } catch (IOException e) {
         throw new UncheckedIOException("create the decisions directory of the contract-from-traffic tests", e);
      }
   }

   @Override
   public void stop() {
      // Nothing started.
   }

   static void exported(int port) {
      if (!EXPORTED_TO.add(port)) {
         return;
      }
      List<BodyCall> calls = new ArrayList<>(
            IntStream.range(0, 40).mapToObj(ContractFromTrafficSources::creation).toList());
      calls.add(new BodyCall("GET", "/orders/C-1042", "", "", 200, "{\"id\":\"C-1042\",\"status\":\"PAID\"}"));
      calls.add(new BodyCall("GET", "/orders/C-1099", "", "", 200, "{\"id\":\"C-1099\",\"status\":\"SHIPPED\"}"));
      calls.add(new BodyCall("GET", "/orders/history", "", "", 200, "[{\"id\":\"C-1042\"}]"));
      calls.add(new BodyCall("POST", "/orders", "", "{\"customer\":{\"id\":\"C-90\"", 201, "{}"));
      calls.add(new BodyCall("POST", "/orders", "", "{\"total\":1e99999999999}", 201, "{}"));
      calls.add(new BodyCall(
            "POST", "/orders", "api_key=" + KEY + "&page=2&sk_live_abc", "{\"password\":\"" + PASSWORD
                  + "\",\"keys\":{\"" + KEY + "\":1,\"lea.durand@example.com\":2," + "\"2024-01-31\":3,\"C-1042\":4}}",
            201, "{}"));
      int status = OtlpExports.export(port, OtlpExports.ORDERS_TOKEN, OtlpExports.exportBodies(FLOW, calls))
            .statusCode();
      if (status != 200) {
         throw new IllegalStateException("the export was answered " + status);
      }
   }

   private static BodyCall creation(int index) {
      String email = index < 37 ? ",\"email\":\"client" + index + "@example.com\"" : "";
      String quantity = index < 38 ? String.valueOf(index % 5 + 1) : "\"two\"";
      String holder = index < 2 ? ",\"holder\":\"***\"" : ",\"holder\":\"Lea Durand\"";
      return new BodyCall("POST", "/orders", "",
            "{\"customer\":{\"id\":\"C-" + index + "\"" + email + "},\"quantity\":" + quantity + holder + "}", 201,
            "{\"id\":\"O-" + index + "\",\"status\":\"CREATED\"}");
   }
}
