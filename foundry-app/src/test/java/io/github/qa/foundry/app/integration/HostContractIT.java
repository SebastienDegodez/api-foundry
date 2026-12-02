package io.github.qa.foundry.app.integration;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.containsString;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.nullValue;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.junit.TestProfile;
import org.junit.jupiter.api.Test;

/**
 * Foundry's side of the host contract (E5.6): Microcks' page loads the web
 * component's module without a Foundry session, and may call the HTTP resources
 * with the person's bearer token from its own origin.
 */
@QuarkusTest
@TestProfile(InMicrocks.class)
class HostContractIT {

   @Test
   void microcksLoadsTheModuleWithoutAFoundrySession() {
      given().header("Origin", MicrocksHost.microcks()).when().get("/component/microcks-foundry.js").then()
            .statusCode(200).header("Access-Control-Allow-Origin", equalTo(MicrocksHost.microcks()))
            .body(containsString("microcks-foundry"));
   }

   @Test
   void microcksLoadsItsFoundryExtension() {
      given().header("Origin", MicrocksHost.microcks()).when().get("/component/microcks-extension.js").then()
            .statusCode(200).header("Access-Control-Allow-Origin", equalTo(MicrocksHost.microcks()))
            .body(containsString("microcks-foundry"));
   }

   @Test
   void microcksMayCallTheResourcesWithTheBearerTokenFromItsOrigin() {
      given().header("Origin", MicrocksHost.microcks()).header("Access-Control-Request-Method", "GET")
            .header("Access-Control-Request-Headers", "authorization,accept-language").when().options("/api/team-space")
            .then().statusCode(200).header("Access-Control-Allow-Origin", equalTo(MicrocksHost.microcks()))
            .header("Access-Control-Allow-Headers", containsString("authorization"));
   }

   @Test
   void anotherOriginIsNotAllowed() {
      given().header("Origin", "https://elsewhere.example").header("Access-Control-Request-Method", "GET").when()
            .options("/api/team-space").then().header("Access-Control-Allow-Origin", nullValue());
   }

   @Test
   void aTokenOfMicrocksUiOpensTheTeamSpace() {
      given().auth().oauth2(MicrocksHost.claireToken("microcks-app-js")).accept("application/json").when()
            .get("/api/team-space").then().statusCode(200).body("teamSpace", equalTo("payments-team"));
   }

   @Test
   void aTokenIssuedForAnotherClientOfTheRealmIsRefused() {
      given().auth().oauth2(MicrocksHost.claireToken("another-app")).accept("application/json").when()
            .get("/api/team-space").then().statusCode(401);
   }
}
