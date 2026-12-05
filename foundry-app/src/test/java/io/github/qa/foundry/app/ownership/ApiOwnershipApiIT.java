package io.github.qa.foundry.app.ownership;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.contains;
import static org.hamcrest.Matchers.empty;
import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.app.audit.AuditSources;
import io.github.qa.foundry.app.github.GitHubSimulation;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * The API ownership rule through the HTTP resources (§11 Isolation, E1.1,
 * E1.9): a real Microcks in a container ({@link AuditSources}) holds Order API
 * 1.3, whose importer reads payments/order-api (bound to audit-team), Shop API
 * 1.0, whose importer reads shop/shop-api (bound to shop-team), and Payment API
 * 2.1, imported without repository (common); Foundry reads the importers from
 * Microcks' own {@code GET /api/jobs}. The Gherkin scenarios run at the
 * use-case level in foundry-application (api-ownership.feature). Needs Docker
 * (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = AuditSources.class, restrictToAnnotatedClass = true)
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = {"audit-team", "shop-team"})
class ApiOwnershipApiIT {
   private static final String TEAM_SPACE = "Foundry-Team-Space";
   private static final byte[] FEATURE = "Feature: Lina\n\n  Scenario: Consulter\n    When Lina consulte\n"
         .getBytes(java.nio.charset.StandardCharsets.UTF_8);

   // AC-01 (walking skeleton): every team sees every API, with its owner and its
   // Microcks labels
   @Test
   void AC01_everyTeamSeesEveryApiWithItsOwnerAndLabels() {
      given().header(TEAM_SPACE, "audit-team").get("/api/microcks/apis").then().statusCode(200)
            .body("find { it.name == 'Order API' }.owners", contains("audit-team"))
            .body("find { it.name == 'Order API' }.mine", equalTo(true))
            .body("find { it.name == 'Order API' }.changeable", equalTo(true))
            .body("find { it.name == 'Order API' }.labels", contains("domain=orders", "status=GA"))
            .body("find { it.name == 'Shop API' }.owners", contains("shop-team"))
            .body("find { it.name == 'Shop API' }.changeable", equalTo(false))
            .body("find { it.name == 'Payment API' }.owners", empty())
            .body("find { it.name == 'Payment API' }.common", equalTo(true))
            .body("find { it.name == 'Payment API' }.changeable", equalTo(true));
   }

   // AC-02: another team's API is never changed; AC-03: a common API is changed
   // by any team
   @Test
   void AC02_AC03_aTeamProposesTheExamplesOfItsOwnAndCommonApisOnly() {
      given().header(TEAM_SPACE, "audit-team").header("Accept-Language", "fr").formParam("name", "Shop API")
            .formParam("version", "1.0").post("/api/proposals/microcks").then().statusCode(403)
            .body("reason", equalTo("ApiOwnedByAnotherTeam"))
            .body("message", equalTo("Shop API 1.0 appartient à l'équipe shop-team : seule son équipe la modifie"));
      given().header(TEAM_SPACE, "shop-team").formParam("name", "Shop API").formParam("version", "1.0")
            .post("/api/proposals/microcks").then().statusCode(201);
      given().header(TEAM_SPACE, "audit-team").formParam("name", "Payment API").formParam("version", "2.1")
            .post("/api/proposals/microcks").then().statusCode(201);
   }

   // Proposal routes of a contract the team brings: an uploaded file of
   // another team's API is refused like its Microcks import
   @Test
   void anUploadedContractOfAnotherTeamsApiGivesNoExamples() {
      given().header(TEAM_SPACE, "audit-team")
            .multiPart("contract", ReferenceDatasets.path(AuditSources.SHOP_CONTRACT).toFile(), "application/yaml")
            .post("/api/proposals").then().statusCode(403).body("reason", equalTo("ApiOwnedByAnotherTeam"))
            .body("parameters", equalTo(List.of("Shop API 1.0", "shop-team")))
            .body("message", equalTo("Shop API 1.0 belongs to the team shop-team: only its team changes it"));
      given().header(TEAM_SPACE, "shop-team")
            .multiPart("contract", ReferenceDatasets.path(AuditSources.SHOP_CONTRACT).toFile(), "application/yaml")
            .post("/api/proposals").then().statusCode(201);
   }

   // AC-04: the audit of an API is its team's alone; a common API's, every team's
   @Test
   void AC04_theAuditOfAnApiIsItsTeamsAloneAndACommonApisEveryTeams() {
      JsonPath audit = given().header(TEAM_SPACE, "audit-team").post("/api/audits").then().statusCode(200).extract()
            .jsonPath();
      assertEquals(List.of("Order API git false", "Order API microcks false", "Payment API microcks true"),
            rows(audit));
      JsonPath shop = given().header(TEAM_SPACE, "shop-team").post("/api/audits").then().statusCode(200).extract()
            .jsonPath();
      assertEquals(List.of("Payment API microcks true", "Shop API microcks false"), rows(shop));

      String shopKey = shop.getString("contracts.find { it.apiName == 'Shop API' }.key");
      given().header(TEAM_SPACE, "audit-team").queryParam("contract", shopKey).get("/api/audits/findings").then()
            .statusCode(404).body("reason", equalTo("ContractAuditNotFound"));
      given().header(TEAM_SPACE, "audit-team").get("/api/audits").then().statusCode(200)
            .body("contracts.find { it.apiName == 'Payment API' }.common", equalTo(true));
   }

   // Step 2 of Generate (#197): the scenarios of an API Microcks imported,
   // named by name and version, follow the ownership rule before its contract
   // is read
   @Test
   void theScenariosOfAnotherTeamsImportedApiGiveNoExamples() {
      given().header(TEAM_SPACE, "audit-team").multiPart("name", "Shop API").multiPart("version", "1.0")
            .multiPart("features", "lina.feature", FEATURE, "text/plain").post("/api/proposals/scenarios").then()
            .statusCode(403).body("reason", equalTo("ApiOwnedByAnotherTeam"))
            .body("message", equalTo("Shop API 1.0 belongs to the team shop-team: only its team changes it"));
      given().header(TEAM_SPACE, "shop-team").multiPart("name", "Shop API").multiPart("version", "1.0")
            .multiPart("features", "lina.feature", FEATURE, "text/plain").post("/api/proposals/scenarios").then()
            .statusCode(201);
   }

   private static List<String> rows(JsonPath overview) {
      return overview.getList("contracts", Map.class).stream()
            .map(contract -> contract.get("apiName") + " " + contract.get("source") + " " + contract.get("common"))
            .sorted().toList();
   }
}
