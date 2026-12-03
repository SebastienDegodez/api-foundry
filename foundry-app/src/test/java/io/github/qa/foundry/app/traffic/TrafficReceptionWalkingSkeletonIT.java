package io.github.qa.foundry.app.traffic;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import jakarta.inject.Inject;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * Walking skeleton of « Karim reçoit le trafic de sa préproduction et voit les
 * échanges reçus » (E2.1, E2.7; FR-201): the recorded pastry session, exported
 * in protobuf with the token of payments-team to Foundry's OTLP receiver on its
 * own port, through the production wiring, then read back by the HTTP resource
 * of the team space.
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class TrafficReceptionWalkingSkeletonIT {
   @Inject
   OtlpReceiver receiver;

   // Walking skeleton of AC-01 — Réception des traces
   @Test
   void AC01_karimExportsHisPreproductionTrafficAndFoundryKeepsItsExchanges() {
      int before = given().get("/api/traffic").then().statusCode(200).extract().path("exchanges");

      assertEquals(200,
            OtlpExports.export(receiver.port(), OtlpExports.PAYMENTS_TOKEN, OtlpExports.session()).statusCode());

      given().get("/api/traffic").then().statusCode(200).body("receiving", equalTo(true)).body("exchanges",
            equalTo(before + 12));
      given().get("/api/traffic/exchanges").then().statusCode(200)
            .body("find { it.path == '/pastry/Baba' }.method", equalTo("GET"))
            .body("find { it.path == '/pastry/Baba' }.status", equalTo(200))
            .body("find { it.path == '/pastry/Baba' }.responseHeaders",
                  equalTo(Map.of("content-type", "application/json")))
            .body("find { it.path == '/pastry/Baba' }.responseBody", equalTo(
                  "{\"name\":\"Baba\",\"description\":\"Delicieux Baba\",\"size\":\"L\",\"price\":3.6,\"status\":\"available\"}"));
   }
}
