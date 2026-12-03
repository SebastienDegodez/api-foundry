package io.github.qa.foundry.app.traffic;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.everyItem;
import static org.hamcrest.Matchers.hasItem;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;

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
 * (E2.3; FR-203), with API Pastry 2.0 imported into a real Microcks in a
 * container: each exchange of {@code GET /pastry/Baba} is a candidate of the
 * operation {@code GET /pastry/{name}}, named {@code traffic-N}, without the
 * request headers the session carried; API Pastry belongs to no team
 * repository, so the proposal says it is common. Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = TrafficSources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "karim", roles = "payments-team")
class TrafficCandidatesApiIT {
   @Inject
   OtlpReceiver receiver;

   // AC-04 — Exemples candidats, with the ownership of the API (common API)
   @Test
   void AC04_theExchangesBecomeCandidatesOfApiPastryOpenedAsAProposalWithTheCommonApiNote() {
      assertEquals(200,
            OtlpExports.export(receiver.port(), OtlpExports.PAYMENTS_TOKEN, OtlpExports.session()).statusCode());
      JsonPath listener = given().get("/api/traffic").then().statusCode(200).extract().jsonPath();
      int exchanges = listener.getInt("exchanges");

      given().get("/api/traffic/candidates").then().statusCode(200)
            .body("apis.find { it.apiName == 'API Pastry' }.apiVersion", equalTo("2.0"))
            .body("apis.find { it.apiName == 'API Pastry' }.candidates", equalTo(exchanges))
            .body("apis.find { it.apiName == 'API Pastry' }.operations", equalTo(1))
            .body("apis.find { it.apiName == 'API Pastry' }.incomplete", equalTo(listener.getInt("incomplete")))
            .body("apis.find { it.apiName == 'API Pastry' }.common", equalTo(true));

      JsonPath proposal = given().contentType("application/json")
            .body(Map.of("apiName", "API Pastry", "apiVersion", "2.0")).post("/api/traffic/candidates").then()
            .statusCode(201).body("items.operation", everyItem(equalTo("GET /pastry/{name}")))
            .body("items.technique", everyItem(equalTo("traffic"))).body("items.itemName", hasItem("traffic-1"))
            .body("notes.reason", hasItem("CommonApi")).extract().jsonPath();

      assertEquals(exchanges, proposal.getList("items").size());
      List<String> contents = proposal.getList("files.content");
      String files = String.join("\n", contents);
      assertFalse(files.contains("karim-session"), files);
      assertFalse(files.contains("authorization"), files);
      List<String> incomplete = proposal.getList("items.notes.flatten().reason");
      assertEquals(listener.getInt("incomplete"), incomplete.stream().filter("IncompleteExchange"::equals).count());
   }
}
