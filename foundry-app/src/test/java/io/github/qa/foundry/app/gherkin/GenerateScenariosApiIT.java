package io.github.qa.foundry.app.gherkin;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import io.restassured.specification.RequestSpecification;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.List;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;

/**
 * Story #197 (EP-008-S02) through the HTTP resources, with the real
 * io.cucumber:gherkin reader and swagger-parser: step 2 of Generate checks each
 * attached feature file against the chosen contract
 * ({@code POST /api/proposals/scenarios/check}, multipart {@code contract},
 * {@code feature}, {@code featurePath}; 200 with {@code path},
 * {@code scenarios}, {@code linkedOperations}), and the generation from
 * scenarios keeps its feature files bounded (20 files, 256 Ki characters each).
 * Claims API 0.9 and {@code features/claims.feature} (3 tagged scenarios) are
 * the reference dataset {@code claims-api-0.9-scenarios}. The Gherkin scenarios
 * run at the use-case level in foundry-application
 * (generate-scenarios.feature).
 */
@QuarkusTest
@TestSecurity(user = "lina", roles = "qa-team")
class GenerateScenariosApiIT {
   static final String CONTRACT = "reference/claims-api-0.9-scenarios/claims-api-0.9.yaml";
   static final String CLAIMS_FEATURE = "reference/claims-api-0.9-scenarios/features/claims.feature";
   private static final String FEATURE_PATH = "features/claims.feature";

   // Walking skeleton of S1_Lina joint claims.feature — AC-01: the file is
   // accepted with its 3 scenarios linked to 3 operations
   @Test
   void S1_theAttachedFeatureIsCheckedAgainstTheChosenContract() {
      given().accept(ContentType.JSON).multiPart("contract", ReferenceDatasets.path(CONTRACT).toFile())
            .multiPart("feature", "claims.feature", bytes(CLAIMS_FEATURE), "text/plain")
            .multiPart("featurePath", FEATURE_PATH).when().post("/api/proposals/scenarios/check").then().statusCode(200)
            .body("path", equalTo(FEATURE_PATH)).body("scenarios", equalTo(3)).body("linkedOperations", equalTo(3));
   }

   // AC-01 — the proposal holds the examples of the scenarios, with their
   // origin
   @Test
   void AC01_theProposalHoldsTheExamplesOfTheScenariosWithTheirOrigin() {
      JsonPath answer = scenarios(request().multiPart("features", "claims.feature", bytes(CLAIMS_FEATURE), "text/plain")
            .multiPart("featurePaths", FEATURE_PATH)).statusCode(201).extract().jsonPath();

      assertEquals(List.of("gherkin", "gherkin", "gherkin"), answer.getList("proposal.items.technique"));
      assertEquals(List.of(FEATURE_PATH + "#consulter-un-sinistre", FEATURE_PATH + "#declarer-un-sinistre",
            FEATURE_PATH + "#clore-un-sinistre"), answer.getList("proposal.items.scenario.reference"));
      assertEquals("gherkin " + FEATURE_PATH + "#declarer-un-sinistre", answer.getString(
            "proposal.items.find { it.itemName == 'declarer-un-sinistre-1' }.values.find { it.path == 'request.body.id' }.origin"));
   }

   // AC-02 — a file that is not Gherkin is refused, named, in the caller's
   // language
   @Test
   void AC02_aFileThatIsNotGherkinIsRefusedWithItsCause() {
      check("claims-api-0.9.yaml", bytes(CONTRACT)).statusCode(422)
            .body("reason", equalTo("ScenarioFileWithoutScenario"))
            .body("message", equalTo("claims-api-0.9.yaml holds no Gherkin scenario Foundry can read"));
   }

   @Test
   void aFileThatIsNotUtf8TextIsRefusedNeverAServerError() {
      check("binary.feature", new byte[]{(byte) 0xC3, (byte) 0x28, (byte) 0xFF}).statusCode(422).body("reason",
            equalTo("ScenarioFileNotText"));
   }

   @Test
   void aFileLongerThanTheBoundIsRefusedUnread() {
      check("long.feature", longFeature()).statusCode(413).body("reason", equalTo("ScenarioFileTooLong"));
   }

   @Test
   void aFeatureFileWithAByteOrderMarkIsReadLikeAnyOther() {
      byte[] feature = bytes(CLAIMS_FEATURE);
      byte[] marked = new byte[feature.length + 3];
      marked[0] = (byte) 0xEF;
      marked[1] = (byte) 0xBB;
      marked[2] = (byte) 0xBF;
      System.arraycopy(feature, 0, marked, 3, feature.length);
      check("claims.feature", marked).statusCode(200).body("scenarios", equalTo(3)).body("linkedOperations",
            equalTo(3));
   }

   @Test
   void aContractThatIsNotUtf8TextIsRefusedNeverAServerError() {
      given().accept(ContentType.JSON)
            .multiPart("contract", "claims.yaml", new byte[]{(byte) 0xC3, (byte) 0x28, (byte) 0xFF}, "application/yaml")
            .multiPart("features", "claims.feature", bytes(CLAIMS_FEATURE), "text/plain").when()
            .post("/api/proposals/scenarios").then().statusCode(422).body("reason", equalTo("ContractNotReadable"));
   }

   @Test
   void aCheckWithoutFileIsABadRequest() {
      given().accept(ContentType.JSON).multiPart("contract", ReferenceDatasets.path(CONTRACT).toFile()).when()
            .post("/api/proposals/scenarios/check").then().statusCode(400)
            .body("reason", equalTo("ScenarioFileMissing"));
   }

   @Test
   void aGenerationWithMoreThanTwentyFeatureFilesIsRefused() {
      RequestSpecification request = request();
      IntStream.rangeClosed(1, 21).forEach(
            rank -> request.multiPart("features", "claims-" + rank + ".feature", bytes(CLAIMS_FEATURE), "text/plain"));
      scenarios(request).statusCode(413).body("reason", equalTo("TooManyScenarioFiles"));
   }

   @Test
   void aGenerationWithAFeatureFileLongerThanTheBoundIsRefused() {
      scenarios(request().multiPart("features", "long.feature", longFeature(), "text/plain")).statusCode(413)
            .body("reason", equalTo("ScenarioFileTooLong"));
   }

   private static io.restassured.response.ValidatableResponse check(String name, byte[] content) {
      return given().accept(ContentType.JSON).multiPart("contract", ReferenceDatasets.path(CONTRACT).toFile())
            .multiPart("feature", name, content, "text/plain").when().post("/api/proposals/scenarios/check").then();
   }

   private static RequestSpecification request() {
      return given().accept(ContentType.JSON).multiPart("contract", ReferenceDatasets.path(CONTRACT).toFile());
   }

   private static io.restassured.response.ValidatableResponse scenarios(RequestSpecification request) {
      return request.when().post("/api/proposals/scenarios").then();
   }

   private static byte[] longFeature() {
      return ("Feature: Long\n  Scenario: Long\n    When " + "a".repeat(256 * 1024) + "\n")
            .getBytes(StandardCharsets.UTF_8);
   }

   static byte[] bytes(String resource) {
      try {
         return Files.readAllBytes(ReferenceDatasets.path(resource));
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
