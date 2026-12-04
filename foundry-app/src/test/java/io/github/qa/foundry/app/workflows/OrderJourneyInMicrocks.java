package io.github.qa.foundry.app.workflows;

import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.app.shared.MicrocksV2;
import io.restassured.specification.RequestSpecification;
import java.util.List;
import java.util.Map;

/**
 * The journey « create, pay, read the order and its payment » played on the
 * mocks of the reference Order API 1.3 in a {@link MicrocksV2} workflow
 * session.
 */
final class OrderJourneyInMicrocks {
   /** The source description of Foundry's documents, linked to Order API 1.3. */
   static final Map<String, String> ORDER_API = Map.of("order-api", "Order API:1.3");
   static final List<String> FOUR_PASSED_STEPS = List.of("PASSED", "PASSED", "PASSED", "PASSED");

   private final MicrocksV2 microcks;
   private final String session;

   OrderJourneyInMicrocks(MicrocksV2 microcks, String session) {
      this.microcks = microcks;
      this.session = session;
   }

   void createTheOrder() {
      call().body(Map.of("reference", "ORD-104233")).post("/orders").then().statusCode(201);
   }

   void payTheOrderAndReadIt() {
      assertEquals(List.of(201, 201, 200, 200), tryToPayTheOrderAndReadIt());
   }

   /** The same four calls, whatever the mocks answer; answers their statuses. */
   List<Integer> tryToPayTheOrderAndReadIt() {
      return List.of(call().body(Map.of("reference", "ORD-104233")).post("/orders").statusCode(),
            call().body(Map.of("amount", 42.5)).post("/orders/ORD-104233/payments").statusCode(),
            call().get("/orders/ORD-104233").statusCode(), call().get("/payments/PAY-5531").statusCode());
   }

   private RequestSpecification call() {
      return microcks.mock(session, "Order API", "1.3");
   }
}
