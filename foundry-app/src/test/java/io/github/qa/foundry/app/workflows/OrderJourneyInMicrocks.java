package io.github.qa.foundry.app.workflows;

import io.github.qa.foundry.app.shared.MicrocksV2;
import io.restassured.specification.RequestSpecification;
import java.util.List;
import java.util.Map;

/**
 * The journey « create, pay, read the order and its payment » played on the
 * mocks of the reference Order API 1.3 in a {@link MicrocksV2} workflow
 * session, with the contract's own examples.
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
      createTheOrder();
      call().body(Map.of("amount", 42.5)).post("/orders/ORD-104233/payments").then().statusCode(201);
      call().get("/orders/ORD-104233").then().statusCode(200);
      call().get("/payments/PAY-5531").then().statusCode(200);
   }

   private RequestSpecification call() {
      return microcks.mock(session, "Order API", "1.3");
   }
}
