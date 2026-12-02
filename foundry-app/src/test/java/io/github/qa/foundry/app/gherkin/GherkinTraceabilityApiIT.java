package io.github.qa.foundry.app.gherkin;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertArrayEquals;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;
import static org.hamcrest.Matchers.equalTo;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import io.restassured.specification.RequestSpecification;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.URISyntaxException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;
import tools.jackson.databind.JsonNode;
import tools.jackson.dataformat.yaml.YAMLMapper;

/**
 * The rules of story #18 that need the real adapters: the io.cucumber:gherkin
 * reader of the reference {@code pastry.feature} and
 * {@code order-flow.feature}, the {@code .foundry/mappings.yaml} of the qa-team
 * space and the YAML writer of the examples file. Their Gherkin scenarios run
 * at the use-case level in foundry-application.
 * {@code POST /api/proposals/scenarios}, multipart {@code contract},
 * {@code features} and {@code featurePaths} (the repository path of each
 * feature, at the same rank): GenerateExamplesFromScenarios then
 * RetrieveProposal and TraceScenarios; 201 with {@code proposal} (the proposal
 * review, each item with its {@code scenario.reference} and
 * {@code scenario.link}) and {@code coverage} ({@code links[].scenario},
 * {@code links[].operation}, {@code links[].origin}, {@code orphanReferences},
 * {@code uncoveredScenarios}).
 */
@QuarkusTest
class GherkinTraceabilityApiIT {
   private static final String DATASET = "reference/gherkin-pastry/";
   private static final String PASTRY_FEATURE = "features/pastry.feature";
   private static final String ORDER_FLOW_FEATURE = "features/order-flow.feature";
   private static final YAMLMapper YAML = new YAMLMapper();

   // S1_Claire relie « Commander un millefeuille » par une référence — AC-01
   @Test
   @TestSecurity(user = "claire", roles = "qa-team")
   void S1_theReferencedScenarioIsTracedAndItsFeatureFileIsUnchanged() throws IOException {
      byte[] before = Files.readAllBytes(resource(DATASET + PASTRY_FEATURE));

      JsonPath answer = generate(PASTRY_FEATURE);

      Map<String, Object> scenario = answer
            .getMap("proposal.items.find { it.operation == 'GET /pastry/{name}' }.scenario");
      assertEquals(Map.of("reference", "features/pastry.feature#commander-un-millefeuille", "link", "reference"),
            scenario);
      assertArrayEquals(before, Files.readAllBytes(resource(DATASET + PASTRY_FEATURE)));
   }

   // S2_Claire déclare une fois le pas pour ses 7 scénarios — AC-02
   @Test
   @TestSecurity(user = "claire", roles = "qa-team")
   void S2_theSevenScenariosOfTheStepPatternAreLinkedWithTheirParameters() {
      JsonPath answer = generate(ORDER_FLOW_FEATURE);

      List<String> byPattern = answer
            .getList("coverage.links.findAll { it.origin == 'pattern' && it.operation == 'POST /orders' }.scenario");
      assertEquals(7, byPattern.size(), byPattern.toString());
      Map<String, Object> name = answer.getMap(
            "proposal.items.find { it.itemName == 'commander-un-croissant' }.values.find { it.path == 'request.body.name' }");
      assertEquals("\"Croissant\"", name.get("value"));
      assertEquals("gherkin features/order-flow.feature#commander-un-croissant", name.get("origin"));
   }

   // S3_Le tag de Claire prime sur le motif — AC-03
   @Test
   @TestSecurity(user = "claire", roles = "qa-team")
   void S3_theTagWinsOverThePatternAndTheLinkOriginIsShown() {
      JsonPath answer = generate(ORDER_FLOW_FEATURE);

      assertEquals(
            Map.of("scenario", "features/order-flow.feature#consulter-un-millefeuille", "operation",
                  "GET /pastry/{name}", "origin", "tag"),
            answer.getMap("coverage.links.find { it.scenario.endsWith('#consulter-un-millefeuille') }"));
      assertEquals("tag",
            answer.getString("proposal.items.find { it.itemName == 'consulter-un-millefeuille' }.scenario.link"));
   }

   // S4_Une ligne d'Examples, un exemple — AC-04
   @Test
   @TestSecurity(user = "claire", roles = "qa-team")
   void S4_eachExamplesRowGivesOneExampleAndTheRowOutsideTheContractIsMarkedInvalid() {
      JsonPath answer = generate(PASTRY_FEATURE);

      for (String valid : List.of("commander-une-patisserie-1", "commander-une-patisserie-2")) {
         assertEquals("gherkin", answer.getString("proposal.items.find { it.itemName == '" + valid + "' }.technique"));
         assertEquals(List.of(), answer.getList("proposal.items.find { it.itemName == '" + valid + "' }.notes.reason"));
      }
      String invalid = "proposal.items.find { it.itemName == 'commander-une-patisserie-3' }";
      assertEquals("gherkin", answer.getString(invalid + ".technique"));
      assertEquals(List.of(Map.of("path", "request.body.size", "reason", "OutsideContract")),
            answer.getList(invalid + ".notes"));
      JsonNode orders = YAML.readTree(answer.getString("proposal.files[0].content")).path("operations")
            .path("POST /orders");
      assertEquals(List.of("commander-une-patisserie-1", "commander-une-patisserie-2"),
            List.copyOf(orders.propertyNames()));
      assertFalse(orders.has("nominal"));
   }

   // A required path parameter no source gives a value is filled all the same:
   // Microcks dispatches GET /pastry/{name} on it (PRD §5)
   @Test
   @TestSecurity(user = "claire", roles = "qa-team")
   void theRequiredPathParameterOfAScenarioExampleIsFilled() {
      JsonPath answer = generate(PASTRY_FEATURE);

      JsonNode reading = YAML.readTree(answer.getString("proposal.files[0].content")).path("operations")
            .path("GET /pastry/{name}").path("commander-un-millefeuille").path("request");
      assertFalse(reading.path("parameters").path("name").asString("").isBlank(), reading.toString());
   }

   // S5_Références orphelines et scénarios non couverts — AC-05
   @Test
   @TestSecurity(user = "claire", roles = "qa-team")
   void S5_theOrphanReferenceAndTheUncoveredScenarioAreReportedAndNothingIsInvented() {
      JsonPath answer = generate(ORDER_FLOW_FEATURE);

      assertEquals(List.of("features/order-flow.feature#annuler-une-commande"),
            answer.getList("coverage.orphanReferences"));
      List<String> uncovered = answer.getList("coverage.uncoveredScenarios");
      assertTrue(uncovered.contains("features/order-flow.feature#suivre-une-livraison"), uncovered.toString());
      List<String> names = answer.getList("proposal.items.itemName");
      assertFalse(names.contains("suivre-une-livraison"), names.toString());
      assertFalse(names.contains("annuler-la-commande"), names.toString());
   }

   // Two feature files whose scenarios share a name, an unnamed scenario, an
   // empty file and a path sent blank: each scenario gets its own example, and
   // nothing answers HTTP 500.
   @Test
   @TestSecurity(user = "claire", roles = "qa-team")
   void sameNamedScenariosOfTwoFilesAnUnnamedOneAndAnEmptyFileEachGiveTheirOwnExample() {
      String scenario = "Feature: Commandes\n\n  @operation:POST_/orders\n  Scenario: Commander un éclair\n"
            + "    When Claire commande un Eclair taille M\n\n  @operation:POST_/orders\n  Scenario:\n"
            + "    When Claire commande un Chou taille S\n";
      JsonPath answer = given().header("Accept-Language", "fr").accept(ContentType.JSON)
            .multiPart("contract", resource(DATASET + "pastry-orders-1.0.yaml").toFile(), "application/yaml")
            .multiPart("features", "a.feature", scenario.getBytes(StandardCharsets.UTF_8), "text/plain")
            .multiPart("features", "b.feature", scenario.getBytes(StandardCharsets.UTF_8), "text/plain")
            .multiPart("features", "empty.feature", new byte[0], "text/plain")
            .multiPart("featurePaths", "features/a.feature").multiPart("featurePaths", " ")
            .multiPart("featurePaths", "features/empty.feature").when().post("/api/proposals/scenarios").then()
            .statusCode(201).extract().jsonPath();

      assertEquals(List.of("commander-un-eclair", "scenario", "commander-un-eclair-2", "scenario-2"),
            answer.getList("proposal.items.itemName"));
      assertEquals(
            List.of("features/a.feature#commander-un-eclair", "features/a.feature#scenario",
                  "b.feature#commander-un-eclair", "b.feature#scenario"),
            answer.getList("proposal.items.scenario.reference"));
   }

   // PRD H12: the scenarios are generated only in a team space the caller
   // belongs to.
   @Test
   @TestSecurity(user = "claire", roles = "qa-team")
   void aTeamSpaceTheCallerDoesNotBelongToIsForbidden() {
      given().header("Accept-Language", "fr").header("Foundry-Team-Space", "payments-team").accept(ContentType.JSON)
            .multiPart("contract", resource(DATASET + "pastry-orders-1.0.yaml").toFile(), "application/yaml")
            .multiPart("features", PASTRY_FEATURE, bytes(DATASET + PASTRY_FEATURE), "text/plain")
            .multiPart("featurePaths", PASTRY_FEATURE).when().post("/api/proposals/scenarios").then().statusCode(403)
            .body("reason", equalTo("NotATeamSpaceMember"));
   }

   private static JsonPath generate(String feature) {
      RequestSpecification request = given().header("Accept-Language", "fr").accept(ContentType.JSON)
            .multiPart("contract", resource(DATASET + "pastry-orders-1.0.yaml").toFile(), "application/yaml")
            .multiPart("features", feature, bytes(DATASET + feature), "text/plain").multiPart("featurePaths", feature);
      return request.when().post("/api/proposals/scenarios").then().statusCode(201).extract().jsonPath();
   }

   private static byte[] bytes(String name) {
      try {
         return Files.readAllBytes(resource(name));
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   private static Path resource(String name) {
      try {
         return Path.of(GherkinTraceabilityApiIT.class.getClassLoader().getResource(name).toURI());
      } catch (URISyntaxException e) {
         throw new IllegalStateException(name, e);
      }
   }
}
