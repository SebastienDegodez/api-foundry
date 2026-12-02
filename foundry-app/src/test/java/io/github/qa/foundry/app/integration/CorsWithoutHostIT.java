package io.github.qa.foundry.app.integration;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.nullValue;

import io.quarkus.test.junit.QuarkusTest;
import org.junit.jupiter.api.Test;

/**
 * Without {@code FOUNDRY_HOST_ORIGINS}, no other origin may call Foundry
 * (E5.6): the browser gets no {@code Access-Control-Allow-Origin} for it.
 */
@QuarkusTest
class CorsWithoutHostIT {

   @Test
   void aForeignOriginIsRefusedWhenNoHostOriginIsSet() {
      given().header("Origin", "https://microcks.elsewhere.example").header("Access-Control-Request-Method", "GET")
            .when().options("/api/team-space").then().header("Access-Control-Allow-Origin", nullValue());
      given().header("Origin", "https://microcks.elsewhere.example").when().get("/component/microcks-foundry.js").then()
            .header("Access-Control-Allow-Origin", nullValue());
   }
}
