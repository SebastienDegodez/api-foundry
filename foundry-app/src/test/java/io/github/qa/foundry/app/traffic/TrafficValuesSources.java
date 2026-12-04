package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.app.traffic.OtlpExports.BodyCall;
import java.util.ArrayList;
import java.util.List;
import java.util.Set;
import java.util.concurrent.ConcurrentHashMap;
import java.util.stream.IntStream;

/**
 * The traffic of the dictionary values tests (E4.7): values-team's Collector
 * exports, once per application started, the service order-api reading orders
 * and customers: 12 orders {@code SHIPPED}, 2 {@code DELAYED}, 5 {@code PAID}
 * (which its dictionary order-status.csv holds), one {@code RETURNED}, 12
 * customers at the synthetic {@code lea.durand@example.com} and 12 at the
 * personal {@code alice.martin@gmail.com}, 3 orders whose status is masked
 * ({@code ***}) and 3 whose status is shaped as a GitHub token, and 3 sign-ups
 * whose request body carries a password, a field its dictionary passwords.csv
 * targets. The team folder is
 * {@code src/test/resources/team-spaces/values-team}.
 */
final class TrafficValuesSources {
   static final String VALUES_TOKEN = "fdy_v4lu35v4lu35v4lu35";
   static final String TEAM = "values-team";
   static final String TOKEN_STATUS = "ghp_" + "abcdefghijklmnopqrstuvwxyz0123456789AB";
   private static final Set<Integer> EXPORTED_TO = ConcurrentHashMap.newKeySet();

   private TrafficValuesSources() {
   }

   static void exported(int port) {
      if (!EXPORTED_TO.add(port)) {
         return;
      }
      List<BodyCall> calls = new ArrayList<>();
      orders(calls, "SHIPPED", 12);
      orders(calls, "DELAYED", 2);
      orders(calls, "PAID", 5);
      orders(calls, "RETURNED", 1);
      orders(calls, "***", 3);
      orders(calls, TOKEN_STATUS, 3);
      IntStream.range(0, 12).forEach(index -> calls.add(new BodyCall("GET", "/customers/C-" + index, "", "", 200,
            "{\"customer\":{\"id\":\"C-" + index + "\",\"email\":\"lea.durand@example.com\"}}")));
      IntStream.range(0, 12).forEach(index -> calls.add(new BodyCall("GET", "/customers/A-" + index, "", "", 200,
            "{\"customer\":{\"id\":\"A-" + index + "\",\"email\":\"alice.martin@gmail.com\"}}")));
      IntStream.range(0, 3).forEach(index -> calls.add(new BodyCall("POST", "/sign-ups", "",
            "{\"user\":{\"password\":\"Sup3r-Secret\",\"status\":\"PENDING\"}}", 201, "{}")));
      int status = OtlpExports.export(port, VALUES_TOKEN, OtlpExports.exportBodies("order-api", calls)).statusCode();
      if (status != 200) {
         throw new IllegalStateException("the export was answered " + status);
      }
   }

   private static void orders(List<BodyCall> calls, String status, int count) {
      IntStream.range(0, count).forEach(index -> calls.add(new BodyCall("GET", "/orders/" + status.hashCode() + index,
            "", "", 200, "{\"order\":{\"id\":\"O-" + index + "\",\"status\":\"" + status + "\"}}")));
   }
}
