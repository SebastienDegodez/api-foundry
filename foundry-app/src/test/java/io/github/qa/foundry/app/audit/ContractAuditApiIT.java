package io.github.qa.foundry.app.audit;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.contains;
import static org.hamcrest.Matchers.containsString;
import static org.hamcrest.Matchers.empty;
import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertEquals;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.networknt.schema.InputFormat;
import com.networknt.schema.Schema;
import com.networknt.schema.SchemaRegistry;
import com.networknt.schema.SpecificationVersion;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.app.github.GitHubSimulation;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import io.restassured.response.Response;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.util.List;
import java.util.stream.StreamSupport;
import org.junit.jupiter.api.Test;

/**
 * Story « Auditer son contrat » through the HTTP resources (E1.9, E1.19):
 * {@code audit-team} audits the contracts of its Microcks, a real one in a
 * container ({@link AuditSources}), and of its repository on GitHub, simulated
 * by Microcks ({@link GitHubSimulation}); each finding cites its rule and
 * version and points to its operation and line; the SARIF report is valid
 * against the SARIF 2.1.0 schema of OASIS. The Gherkin scenarios run at the
 * use-case level in foundry-application (contract-audit.feature). Needs Docker
 * (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = AuditSources.class, restrictToAnnotatedClass = true)
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "audit-team")
class ContractAuditApiIT {
   private static final String TEAM_SPACE = "Foundry-Team-Space";
   private static final Schema SARIF = SchemaRegistry.withDefaultDialect(SpecificationVersion.DRAFT_4)
         .getSchema(read("schema/sarif-schema-2.1.0.json"), InputFormat.JSON);

   // AC-01 — Constat expliqué (FR-109), and AC-02 — Les quatre familles de règles
   @Test
   void AC01_AC02_theAuditOfOrderApiGivesOneExplainedFindingPerFamily() {
      JsonPath overview = given().post("/api/audits").then().statusCode(200).extract().jsonPath();
      assertEquals("foundry v1", overview.getString("ruleset"));
      assertEquals(List.of("Order API 1.3 git 6 1", "Order API 1.3 microcks 2 2", "Payment API 2.1 microcks 0 0"),
            overview.getList("contracts", java.util.Map.class).stream()
                  .map(contract -> contract.get("apiName") + " " + contract.get("apiVersion") + " "
                        + contract.get("source") + " " + contract.get("errors") + " " + contract.get("warnings"))
                  .sorted().toList());

      given().queryParam("contract", key(overview, "Order API", "microcks")).get("/api/audits/findings").then()
            .statusCode(200).body("apiName", equalTo("Order API"))
            .body("findings.citation",
                  contains("audit.references v1", "audit.error-responses v1", "audit.examples v1", "audit.naming v1"))
            .body("findings.family", contains("validity", "error-responses", "examples", "naming"))
            .body("findings.level", contains("error", "error", "warning", "warning"))
            .body("findings[0].arguments", contains("#/components/schemas/Adress"))
            .body("findings[0].places[0].site", equalTo("POST /orders")).body("findings[0].places[0].line", equalTo(20))
            .body("findings[3].arguments", contains("orderId / order_id"))
            .body("findings[3].places.site", contains("GET /orders/{orderId}", "GET /shipments"));
   }

   // AC-03 — Export SARIF (FR-119): 4 findings with their location; a contract
   // without defect gives a report without finding
   @Test
   void AC03_theSarifReportHoldsTheFourFindingsWithTheirLocationAndACleanContractNone() throws IOException {
      JsonPath overview = given().post("/api/audits").then().statusCode(200).extract().jsonPath();

      Response order = given().queryParam("contract", key(overview, "Order API", "microcks")).get("/api/audits/sarif");
      order.then().statusCode(200).contentType(containsString("application/sarif+json")).header("Content-Disposition",
            equalTo("attachment; filename=\"order-api-1.3.sarif\""));
      assertEquals(List.of(), SARIF.validate(order.asString(), InputFormat.JSON));
      JsonNode results = new ObjectMapper().readTree(order.asString()).path("runs").path(0).path("results");
      assertEquals(List.of("audit.references error 20", "audit.error-responses error 8", "audit.examples warning 35",
            "audit.naming warning 38 56"), elements(results).stream().map(ContractAuditApiIT::result).toList());
      assertEquals("Unresolved reference #/components/schemas/Adress. The schema this $ref points to does not exist"
            + " in the contract: consumers, code generators and Microcks cannot read the operation as written."
            + " (audit.references v1)", results.path(0).path("message").path("text").asText());

      Response payment = given().header("Accept-Language", "fr")
            .queryParam("contract", key(overview, "Payment API", "microcks")).get("/api/audits/sarif");
      assertEquals(List.of(), SARIF.validate(payment.asString(), InputFormat.JSON));
      assertEquals(0, new ObjectMapper().readTree(payment.asString()).path("runs").path(0).path("results").size());
   }

   // §11 Isolation: audit-team's audits exist, and another team space sees none
   // of them
   @Test
   @TestSecurity(user = "karim", roles = {"audit-team", "claims-team"})
   void anotherTeamSpaceSeesNoneOfTheseAudits() {
      JsonPath overview = given().header(TEAM_SPACE, "audit-team").post("/api/audits").then().statusCode(200).extract()
            .jsonPath();
      String gitContract = key(overview, "Order API", "git");
      given().header(TEAM_SPACE, "audit-team").queryParam("contract", gitContract).get("/api/audits/findings").then()
            .statusCode(200);

      given().header(TEAM_SPACE, "claims-team").get("/api/audits").then().statusCode(200).body("contracts", empty());
      given().header(TEAM_SPACE, "claims-team").header("Accept-Language", "fr").queryParam("contract", gitContract)
            .get("/api/audits/findings").then().statusCode(404).body("reason", equalTo("ContractAuditNotFound"))
            .body("message", equalTo("aucun audit du contrat git:openapi.yaml dans votre espace d'équipe"));
      given().header(TEAM_SPACE, "claims-team").queryParam("contract", gitContract).get("/api/audits/sarif").then()
            .statusCode(404);
   }

   // §11 Innocuité: Microcks that does not answer does not stop the audit of the
   // repository's contracts
   @Test
   void microcksThatDoesNotAnswerLeavesTheRepositoryContractsAudited() {
      AuditSources.pause();
      try {
         given().post("/api/audits").then().statusCode(200).body("unreached", contains("microcks"))
               .body("contracts.findAll { it.source == 'git' }.apiName", contains("Order API"));
      } finally {
         AuditSources.resume();
      }
   }

   private static String key(JsonPath overview, String apiName, String source) {
      return overview
            .getString("contracts.find { it.apiName == '" + apiName + "' && it.source == '" + source + "' }.key");
   }

   private static String result(JsonNode result) {
      return result.path("ruleId").asText() + " " + result.path("level").asText() + " "
            + String.join(" ",
                  elements(result.path("locations")).stream()
                        .map(location -> location.path("physicalLocation").path("region").path("startLine").asText())
                        .toList());
   }

   private static List<JsonNode> elements(JsonNode array) {
      return StreamSupport.stream(array.spliterator(), false).toList();
   }

   private static String read(String resource) {
      try {
         return Files.readString(ReferenceDatasets.path(resource));
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
