package io.github.qa.foundry.app.ownership;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.empty;
import static org.hamcrest.Matchers.equalTo;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import org.junit.jupiter.api.Test;

/**
 * The API ownership rule fails closed through the HTTP resources (§11
 * Isolation): in a real Microcks in a container
 * ({@link UnlinkedImporterSources}), the importer of Claims API 0.9, reading
 * payments/claims-api (bound to payments-team), was run again and failed, so
 * Microcks no longer names the API it imports. Claims API 0.9 is then of no
 * known owner, never common: every team reads it, no team, not even
 * payments-team, changes it. The Gherkin scenarios run at the use-case level in
 * foundry-application (api-owner-unknown.feature). Needs Docker
 * (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = UnlinkedImporterSources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = {"payments-team", "shipping-team"})
class ApiOwnerUnknownApiIT {
   private static final String TEAM_SPACE = "Foundry-Team-Space";
   private static final byte[] FEATURE = "Feature: Lina\n\n  Scenario: Consulter\n    When Lina consulte\n"
         .getBytes(java.nio.charset.StandardCharsets.UTF_8);

   @Test
   void anApiWhoseImporterFailedIsListedWithAnUnknownOwnerNeverCommon() {
      given().header(TEAM_SPACE, "shipping-team").get("/api/microcks/apis").then().statusCode(200)
            .body("find { it.name == 'Claims API' }.common", equalTo(false))
            .body("find { it.name == 'Claims API' }.changeable", equalTo(false))
            .body("find { it.name == 'Claims API' }.owners", empty());
   }

   @Test
   void aStoppedImporterOfAnotherTeamNeverTakesAnApiWhoseActiveImporterFailed() {
      given().header(TEAM_SPACE, "shipping-team").get("/api/microcks/apis").then().statusCode(200)
            .body("find { it.name == 'Handover API' }.owners", empty())
            .body("find { it.name == 'Handover API' }.common", equalTo(false))
            .body("find { it.name == 'Handover API' }.changeable", equalTo(false))
            .body("find { it.name == 'Draft API' }.common", equalTo(true));
      given().header(TEAM_SPACE, "shipping-team").formParam("name", "Handover API").formParam("version", "1.0")
            .post("/api/proposals/microcks").then().statusCode(403).body("reason", equalTo("ApiOwnerUnknown"));
   }

   @Test
   void aFailedImporterOfAnUnboundRepositoryNeverMakesCommonAnApiAStoppedImporterGivesToATeam() {
      given().header(TEAM_SPACE, "payments-team").get("/api/microcks/apis").then().statusCode(200)
            .body("find { it.name == 'Handoff API' }.owners", empty())
            .body("find { it.name == 'Handoff API' }.common", equalTo(false))
            .body("find { it.name == 'Handoff API' }.changeable", equalTo(false));
      given().header(TEAM_SPACE, "payments-team").formParam("name", "Handoff API").formParam("version", "1.0")
            .post("/api/proposals/microcks").then().statusCode(403).body("reason", equalTo("ApiOwnerUnknown"));
   }

   @Test
   void noTeamProposesTheExamplesOfAnApiOfUnknownOwnerWhileEveryTeamReadsIt() {
      given().header(TEAM_SPACE, "payments-team").header("Accept-Language", "fr").formParam("name", "Claims API")
            .formParam("version", "0.9").post("/api/proposals/microcks").then().statusCode(403)
            .body("reason", equalTo("ApiOwnerUnknown"))
            .body("message", equalTo("Claims API 0.9 n'a pas de propriétaire connu : le dernier import de son"
                  + " importeur Microcks a échoué, Foundry ne peut pas dire quelle équipe la possède. Aucune équipe"
                  + " ne la modifie avant que l'importeur l'importe de nouveau ; adressez-vous à l'administrateur de"
                  + " Microcks."));
      given().header(TEAM_SPACE, "shipping-team").formParam("name", "Claims API").formParam("version", "0.9")
            .post("/api/proposals/microcks").then().statusCode(403).body("reason", equalTo("ApiOwnerUnknown"))
            .body("message",
                  equalTo("Claims API 0.9 has no known owner: the last import of its Microcks importer"
                        + " failed, so Foundry cannot tell which team owns it. No team changes it until the importer"
                        + " imports it again; ask your Microcks administrator."));
      given().header(TEAM_SPACE, "shipping-team").get("/api/microcks/apis/Claims API/0.9").then().statusCode(200);
   }

   @Test
   void anUploadedContractOfAnApiOfUnknownOwnerGivesNoExamples() {
      given().header(TEAM_SPACE, "payments-team")
            .multiPart("contract", ReferenceDatasets.path(UnlinkedImporterSources.CLAIMS_CONTRACT).toFile(),
                  "application/yaml")
            .post("/api/proposals").then().statusCode(403).body("reason", equalTo("ApiOwnerUnknown"));
   }

   // Step 2 of Generate (#197): no team generates the scenarios of an imported
   // API of unknown owner, named by name and version
   @Test
   void theScenariosOfAnImportedApiOfUnknownOwnerGiveNoExamples() {
      given().header(TEAM_SPACE, "payments-team").multiPart("name", "Claims API").multiPart("version", "0.9")
            .multiPart("features", "lina.feature", FEATURE, "text/plain").post("/api/proposals/scenarios").then()
            .statusCode(403).body("reason", equalTo("ApiOwnerUnknown"));
      given().header(TEAM_SPACE, "shipping-team").multiPart("name", "Handover API").multiPart("version", "1.0")
            .multiPart("features", "lina.feature", FEATURE, "text/plain").post("/api/proposals/scenarios").then()
            .statusCode(403).body("reason", equalTo("ApiOwnerUnknown"));
   }
}
