package io.github.qa.foundry.app.aiproviders;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.specification.RequestSpecification;
import java.io.File;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import org.junit.jupiter.api.MethodOrderer;
import org.junit.jupiter.api.Order;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.TestMethodOrder;

/**
 * The AI outputs written once and regenerated only on request, through the real
 * entry point (E1.7, story #200): the team space {@code openai-team} allows the
 * OpenAI-compatible endpoint, simulated by a real Microcks
 * ({@link AiOutputReuseSimulation}), and generates API Pastry 2.0, whose price
 * no deterministic source gives. The engine's calls are read in the team
 * space's journal ({@code ai-calls.jsonl}) of a decisions directory of the
 * test's own. Which values a regeneration replaces, and that a changed
 * operation alone is asked, is proven by ai-output-reuse.feature.
 */
@QuarkusTest
@QuarkusTestResource(value = AiOutputReuseSimulation.class, restrictToAnnotatedClass = true)
@TestMethodOrder(MethodOrderer.OrderAnnotation.class)
@TestSecurity(user = "lina", roles = OpenAiSimulation.SPACE)
class AiOutputReuseApiIT {
   private static final String PASTRY = "reference/api-pastry-2.0-ai/api-pastry-2.0.yaml";
   private static final String PRICE = "items.find { it.operation == 'POST /pastry' }.values.find { it.path == 'request.body.price' }";
   private static final String ORIGIN = "ai openai " + OpenAiSimulation.MODEL;
   private static final ObjectMapper JSON = new ObjectMapper();

   // S1_Lina régénère avec la même graine et retrouve les valeurs de l'IA sans
   // nouvel appel — AC-01: the first generation asks the engine once
   @Test
   @Order(1)
   void S1_theFirstGenerationAsksTheEngineAndWritesItsOutputs() {
      generate(contract(PASTRY)).body(PRICE + ".value", equalTo("12.50")).body(PRICE + ".origin", equalTo(ORIGIN));

      assertEquals(List.of("unwritten-gaps"), reasons());
      assertTrue(Files.isDirectory(space().resolve("ai-outputs")), "no AI output written");
   }

   // AC-01: the next generation takes the written outputs again, without calling
   // the engine
   @Test
   @Order(2)
   void S1_theNextGenerationTakesTheWrittenOutputsWithoutCallingTheEngine() {
      generate(contract(PASTRY)).body(PRICE + ".value", equalTo("12.50")).body(PRICE + ".origin", equalTo(ORIGIN));

      assertEquals(List.of("unwritten-gaps"), reasons());
   }

   // S2_Lina demande à régénérer l'IA — AC-02: the engine is called again and the
   // journal names the call a requested regeneration
   @Test
   @Order(3)
   void S2_aRequestedRegenerationCallsTheEngineAgainAndTheJournalTracesIt() {
      generate(contract(PASTRY).multiPart("regenerateAi", "true")).body(PRICE + ".origin", equalTo(ORIGIN));

      assertEquals(List.of("unwritten-gaps", "requested-regeneration"), reasons());
   }

   // S3_Lina change le contrat de l'opération — AC-03: the changed operation is
   // asked again, as gaps no written output answers
   @Test
   @Order(4)
   void S3_aChangedOperationIsAskedAgain() throws IOException {
      Path changed = Files.createTempFile(Path.of("target"), "api-pastry-2.0-changed", ".yaml");
      Files.writeString(changed,
            Files.readString(ReferenceDatasets.path(PASTRY)).replace("minimum: 0.50", "minimum: 1.00"));

      generate(given().accept(ContentType.JSON).multiPart("contract", changed.toFile(), "application/yaml"))
            .body(PRICE + ".value", equalTo("12.50")).body(PRICE + ".origin", equalTo(ORIGIN));

      assertEquals(List.of("unwritten-gaps", "requested-regeneration", "unwritten-gaps"), reasons());
      assertEquals("POST /pastry request.body.price (price)", calls().get(2).path("input").asText());
   }

   private static RequestSpecification contract(String dataset) {
      File file = ReferenceDatasets.path(dataset).toFile();
      return given().accept(ContentType.JSON).multiPart("contract", file, "application/yaml");
   }

   private static io.restassured.response.ValidatableResponse generate(RequestSpecification request) {
      return request.when().post("/api/proposals").then().statusCode(201).contentType(ContentType.JSON);
   }

   private static List<String> reasons() {
      return calls().stream().map(call -> call.path("reason").asText()).toList();
   }

   private static List<JsonNode> calls() {
      Path journal = space().resolve("ai-calls.jsonl");
      try {
         return Files.readAllLines(journal).stream().filter(line -> !line.isBlank()).map(AiOutputReuseApiIT::parsed)
               .toList();
      } catch (IOException e) {
         throw new UncheckedIOException("read " + journal, e);
      }
   }

   private static JsonNode parsed(String line) {
      try {
         return JSON.readTree(line);
      } catch (IOException e) {
         throw new UncheckedIOException("parse " + line, e);
      }
   }

   private static Path space() {
      return AiOutputReuseSimulation.decisions().resolve(OpenAiSimulation.SPACE);
   }
}
