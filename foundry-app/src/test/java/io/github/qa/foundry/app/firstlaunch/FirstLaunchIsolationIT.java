package io.github.qa.foundry.app.firstlaunch;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.not;
import static org.hamcrest.Matchers.hasKey;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.junit.TestProfile;
import io.restassured.http.ContentType;
import io.restassured.specification.RequestSpecification;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;

/**
 * The first launch keeps each team space to itself (E5.6, §11 Isolation),
 * proven over HTTP with real OIDC tokens from Keycloak: {@code nadia} in
 * {@code payments-team}, {@code karim} in {@code claims-team}. The
 * administrator bound {@code payments/*} to the first, {@code claims/*} to the
 * second.
 */
@QuarkusTest
@TestProfile(StandaloneProfile.class)
class FirstLaunchIsolationIT {
   private static final String TEAM_SPACE = "Foundry-Team-Space";
   private static final String SETUP = "/api/team-space/setup";
   private static final String ORDER_API = """
         {"repository": "payments/order-api", "contractFiles": "**/openapi.{yaml,json}", "delivery": "zip"}""";

   @BeforeEach
   void noTeamFolder() {
      TeamSpacesDirectory.empty();
   }

   @Test
   void aMemberOfAnotherTeamIsRefusedThePaymentsSetupAndItsContracts() {
      RequestSpecification karim = as(KeycloakSignIn.OTHER_USER, KeycloakSignIn.OTHER_PASSWORD).header(TEAM_SPACE,
            "payments-team");

      given().spec(karim).get(SETUP).then().statusCode(403);
      given().spec(karim).contentType(ContentType.JSON).body(ORDER_API).put(SETUP).then().statusCode(403);
      given().spec(karim).queryParam("repository", "payments/order-api").queryParam("files", "**/openapi.*")
            .get(SETUP + "/contracts").then().statusCode(403);

      assertFalse(Files.exists(config("payments-team")));
   }

   // Walking skeleton of S1_Nadia renseigne espace, contrats et livraison et
   // l'espace payments-team est opérationnel
   @Test
   void aRepositoryOutsideTheBindingIsRefusedAsUnknownWhileOneInsideIsRecorded() {
      RequestSpecification nadia = as(KeycloakSignIn.USER, KeycloakSignIn.PASSWORD);

      given().spec(nadia).queryParam("repository", "claims/claims-api").queryParam("files", "**/openapi.*")
            .get(SETUP + "/contracts").then().statusCode(404).body(not(hasKey("paths"))).body(not(hasKey("count")));
      given().spec(nadia).contentType(ContentType.JSON).body("""
            {"repository": "claims/claims-api", "contractFiles": "**/openapi.*", "delivery": "zip"}""").put(SETUP)
            .then().statusCode(404);

      assertFalse(Files.exists(config("payments-team")));
      given().spec(nadia).get(SETUP).then().statusCode(200).body("firstLaunch", equalTo(true));

      given().spec(nadia).contentType(ContentType.JSON).body(ORDER_API).put(SETUP).then().statusCode(200)
            .body("firstLaunch", equalTo(false));
      given().spec(nadia).get(SETUP).then().statusCode(200).body("firstLaunch", equalTo(false))
            .body("repository", equalTo("payments/order-api")).body("delivery", equalTo("zip"));
   }

   // An Azure DevOps repository the administrator bound to the team space is
   // recorded like a GitHub one; its pull requests need no GitHub App (E5.6,
   // E1.5)
   @Test
   void anAzureDevOpsRepositoryInsideTheBindingIsRecordedWithoutTheGitHubApp() throws IOException {
      RequestSpecification nadia = as(KeycloakSignIn.USER, KeycloakSignIn.PASSWORD);

      given().spec(nadia).contentType(ContentType.JSON).body("""
            {"forge": "azure-devops", "repository": "contoso/Claims/claims-api", "contractFiles": "**/openapi.*",
             "delivery": "pull-requests"}""").put(SETUP).then().statusCode(404);
      assertFalse(Files.exists(config("payments-team")));

      given().spec(nadia).contentType(ContentType.JSON).body("""
            {"forge": "azure-devops", "repository": "contoso/Payments/order-api",
             "contractFiles": "**/openapi.{yaml,json}", "delivery": "pull-requests"}""").put(SETUP).then()
            .statusCode(200).body("firstLaunch", equalTo(false)).body("forge", equalTo("azure-devops"))
            .body("repository", equalTo("contoso/Payments/order-api")).body("delivery", equalTo("pull-requests"))
            .body("gitHubAppRequired", equalTo(false));
      given().spec(nadia).get(SETUP).then().statusCode(200).body("forge", equalTo("azure-devops"))
            .body("repository", equalTo("contoso/Payments/order-api")).body("gitHubAppRequired", equalTo(false));
      assertTrue(Files.readString(config("payments-team")).contains("azure-devops"));
   }

   @Test
   void aTeamSpaceConfiguredByHandIsNeverAskedItsFirstLaunch() throws IOException {
      Files.createDirectories(config("payments-team").getParent());
      Files.writeString(config("payments-team"), "seed: 42\nprLanguage: fr\n");
      RequestSpecification nadia = as(KeycloakSignIn.USER, KeycloakSignIn.PASSWORD);

      given().spec(nadia).get(SETUP).then().statusCode(200).body("firstLaunch", equalTo(false));
      given().spec(nadia).contentType(ContentType.JSON).body(ORDER_API).put(SETUP).then().statusCode(409);

      assertEquals("seed: 42\nprLanguage: fr\n", Files.readString(config("payments-team")));
   }

   private static RequestSpecification as(String user, String password) {
      return given().auth().oauth2(KeycloakSignIn.accessToken(user, password));
   }

   private static Path config(String teamSpace) {
      return TeamSpacesDirectory.DIRECTORY.resolve(teamSpace).resolve(".foundry").resolve("config.yaml");
   }
}
