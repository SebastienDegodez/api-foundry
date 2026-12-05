package io.github.qa.foundry.app.traffic;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.empty;
import static org.hamcrest.Matchers.contains;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.everyItem;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;

import io.github.qa.foundry.app.github.GitHubSimulation;
import io.github.qa.foundry.app.traffic.OtlpExports.ServerCall;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import jakarta.inject.Inject;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * The exchanges received become candidate examples of the contract they match
 * (E2.3; FR-203), with real Microcks in a container and its GitHub simulation:
 * Order API 1.3 lives in the repository payments/order-api the administrator
 * binds to audit-team, so audit-team owns it and opens its candidates as a
 * proposal; Payment API 2.1 lives in Microcks only, so it is common and any
 * team opens its candidates; Shop API 1.0 is imported from shop/shop-api, bound
 * to shop-team: its candidates are shown, and opening them is refused (API
 * ownership rule). The two complete reads of an order fall in one class of
 * {@code traffic.dedup v1}: one candidate stands for both (E2.16; FR-216).
 * Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = OwnedApiSources.class, restrictToAnnotatedClass = true)
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "audit-team")
class TrafficCandidatesApiIT {
   static final List<ServerCall> CALLS = List.of(
         new ServerCall("GET", "/orders/A-1001", 200, "{\"orderId\":\"A-1001\",\"status\":\"PAID\"}"),
         new ServerCall("GET", "/orders/A-1002", 200, "{\"orderId\":\"A-1002\",\"status\":\"SHIPPED\"}"),
         new ServerCall("GET", "/orders/A-1003", 200, ""),
         new ServerCall("GET", "/payments/P-9", 200, "{\"paymentId\":\"P-9\"}"),
         new ServerCall("POST", "/baskets", 201, "{\"orderId\":\"S-1\"}"));

   @Inject
   OtlpReceiver receiver;

   // AC-04 — Exemples candidats, on an API the team owns; API ownership rule: a
   // common API is proposed by any team, another team's API is only shown.
   // Walking skeleton of S1_Claire obtient 3 candidats pour 120 lectures de
   // pâtisserie réparties en 3 cas, chacun avec ses appels: one candidate per
   // class, each with the calls it stands for, through the HTTP entry point
   @Test
   void AC04_theExchangesOfAnOwnedOrCommonApiBecomeAProposalAndThoseOfAnotherTeamsApiAreOnlyShown() {
      assertEquals(200,
            OtlpExports.export(receiver.port(), OtlpExports.AUDIT_TOKEN, OtlpExports.export(CALLS, 2)).statusCode());

      given().get("/api/traffic/candidates").then().statusCode(200)
            .body("apis.find { it.apiName == 'Order API' }.source", equalTo("git"))
            .body("apis.find { it.apiName == 'Order API' }.owners", contains("audit-team"))
            .body("apis.find { it.apiName == 'Order API' }.changeable", equalTo(true))
            .body("apis.find { it.apiName == 'Order API' }.candidates", equalTo(2))
            .body("apis.find { it.apiName == 'Order API' }.operations", equalTo(1))
            .body("apis.find { it.apiName == 'Order API' }.incomplete", equalTo(1))
            .body("apis.find { it.apiName == 'Payment API' }.common", equalTo(true))
            .body("apis.find { it.apiName == 'Payment API' }.changeable", equalTo(true))
            .body("apis.find { it.apiName == 'Payment API' }.candidates", equalTo(1))
            .body("apis.find { it.apiName == 'Shop API' }.owners", contains("shop-team"))
            .body("apis.find { it.apiName == 'Shop API' }.changeable", equalTo(false));

      JsonPath proposal = given().contentType("application/json")
            .body(Map.of("apiName", "Order API", "apiVersion", "1.3")).post("/api/traffic/candidates").then()
            .statusCode(201).body("items.operation", everyItem(equalTo("GET /orders/{id}")))
            .body("items.technique", everyItem(equalTo("traffic")))
            .body("items.algorithm", everyItem(equalTo("traffic.dedup v1")))
            .body("items.itemName", contains("traffic-1", "traffic-2")).body("items.observedCalls", contains(2, 1))
            .body("notes", empty()).extract().jsonPath();
      assertEquals(2, proposal.getList("items").size());
      String files = String.join("\n", proposal.<String>getList("files.content"));
      assertFalse(files.contains("secret-of-ines") || files.contains("authorization"), files);
      // The contract's Order requires id, customerId and quantity, which the
      // complete reads leave out (E1.3): one note each, and the incomplete read.
      List<String> reasons = proposal.getList("items.notes.flatten().reason");
      assertEquals(List.of("OutsideContract", "OutsideContract", "OutsideContract", "IncompleteExchange"), reasons);

      given().contentType("application/json").body(Map.of("apiName", "Payment API", "apiVersion", "2.1"))
            .post("/api/traffic/candidates").then().statusCode(201);
      given().contentType("application/json").body(Map.of("apiName", "Shop API", "apiVersion", "1.0"))
            .post("/api/traffic/candidates").then().statusCode(403).body("reason", equalTo("ApiOwnedByAnotherTeam"))
            .body("message", equalTo("Shop API 1.0 belongs to the team shop-team: only its team changes it"));
   }
}
