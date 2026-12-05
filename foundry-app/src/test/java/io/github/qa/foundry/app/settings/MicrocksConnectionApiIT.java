package io.github.qa.foundry.app.settings;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;

import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import org.junit.jupiter.api.Test;

/**
 * Settings zone 6 (PRD §19, NFR-003): the Microcks Foundry reads, the shared
 * Microcks in a container ({@link MicrocksHolder}), with whether it answers;
 * paused, it is reported unreachable and the other settings still answer. Needs
 * Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = MicrocksHolder.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "claire", roles = "payments-qa-team")
class MicrocksConnectionApiIT {

   // AC-01 — zone 6: the Microcks of the instance, its read-only service
   // account and whether it answers
   @Test
   void AC01_zone6ShowsTheMicrocksFoundryReadsAndThatItAnswers() {
      given().accept(ContentType.JSON).when().get("/api/microcks/connection").then().statusCode(200)
            .body("configured", equalTo(true)).body("url", equalTo(MicrocksHolder.microcks().getHttpEndpoint()))
            .body("serviceAccount", equalTo("foundry-reader")).body("reachable", equalTo(true));
   }

   // Example 3 — Microcks injoignable: zone 6 says so without holding the other
   // settings back
   @Test
   void anUnreachableMicrocksIsReportedWithoutHoldingTheOtherSettingsBack() {
      MicrocksHolder.pause();
      try {
         given().accept(ContentType.JSON).when().get("/api/microcks/connection").then().statusCode(200)
               .body("configured", equalTo(true)).body("reachable", equalTo(false));
         given().accept(ContentType.JSON).when().get("/api/team-folder/settings").then().statusCode(200)
               .body("retentionDays", equalTo("7"));
      } finally {
         MicrocksHolder.resume();
      }
   }
}
