package io.github.qa.foundry.app.settings;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.nullValue;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import org.junit.jupiter.api.Test;

/**
 * Settings zone 6 (PRD §19) when the instance names no Microcks: it says so,
 * and nothing is asked of any address.
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "payments-qa-team")
class MicrocksNotConfiguredApiIT {

   @Test
   void withoutAMicrocksZone6SaysNoneIsConfigured() {
      given().accept(ContentType.JSON).when().get("/api/microcks/connection").then().statusCode(200)
            .body("configured", equalTo(false)).body("url", nullValue()).body("reachable", equalTo(false));
   }
}
