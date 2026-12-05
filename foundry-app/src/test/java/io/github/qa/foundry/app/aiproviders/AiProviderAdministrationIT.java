package io.github.qa.foundry.app.aiproviders;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.containsString;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasItem;
import static org.hamcrest.Matchers.not;
import static org.hamcrest.Matchers.notNullValue;
import static org.hamcrest.Matchers.startsWith;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.MethodOrderer;
import org.junit.jupiter.api.Order;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.TestMethodOrder;

/**
 * The administration of the AI providers through the real entry points (E4.5,
 * §11 Audit, §11 Isolation): the instance enables Copilot CLI for every team
 * space (a scripted executable in its place, no network) and the
 * OpenAI-compatible endpoint, simulated by a real Microcks
 * ({@link OpenAiSimulation}), for {@code openai-team} only. Nadia belongs to
 * the group {@code foundry-admins}. The journal is the instance's
 * ({@code target/decisions}), shared with the other tests: only the calls of
 * {@code openai-team} are read.
 */
@QuarkusTest
@QuarkusTestResource(value = OpenAiSimulation.class, restrictToAnnotatedClass = true)
@TestMethodOrder(MethodOrderer.OrderAnnotation.class)
class AiProviderAdministrationIT {
   private static final String PASTRY = "reference/api-pastry-2.0-ai/api-pastry-2.0.yaml";
   private static final String PRICE = "items.find { it.operation == 'POST /pastry' }.values.find { it.path == 'request.body.price' }";

   // Walking skeleton of S1_Nadia active Copilot CLI pour tous les espaces et
   // chaque espace peut le choisir — AC-01: the providers the instance enables,
   // the spaces each serves, never a secret
   @Test
   @TestSecurity(user = "nadia", roles = "foundry-admins")
   void S1_walkingSkeleton_nadiaReadsTheProvidersAndTheSpacesEachServes() {
      JsonPath providers = given().accept(ContentType.JSON).get("/api/admin/ai-providers").then().statusCode(200)
            .extract().jsonPath();

      Map<String, Object> copilot = provider(providers, "copilot-cli");
      assertEquals(true, copilot.get("everySpace"));
      assertEquals("gpt-4.1", copilot.get("model"));
      assertEquals("COPILOT_GITHUB_TOKEN", copilot.get("credential"));
      Map<String, Object> openAi = provider(providers, "openai");
      assertEquals(false, openAi.get("everySpace"));
      assertEquals(List.of(OpenAiSimulation.SPACE), openAi.get("spaces"));
      assertEquals(OpenAiSimulation.MODEL, openAi.get("model"));
      assertEquals(OpenAiSimulation.url(OpenAiSimulation.SERVICE).toString(), openAi.get("endpoint"));
   }

   // AC-01: no team member reads, nor changes, the providers of the instance
   @Test
   @TestSecurity(user = "karim", roles = "payments-team")
   void S1_aTeamMemberIsNotAnAdministrator() {
      given().accept(ContentType.JSON).header("Accept-Language", "en").get("/api/admin/ai-providers").then()
            .statusCode(403).body("reason", equalTo("NotAnAdministrator"))
            .body("message", containsString("administrator"));
      given().accept(ContentType.JSON).get("/api/admin/ai-usage").then().statusCode(403);
   }

   // AC-01: the group of the administrators is never a team space, so an
   // administrator who is also a team member works in their one team space
   @Test
   @TestSecurity(user = "nadia", roles = {"foundry-admins", "claims-team"})
   void S1_theAdministratorsGroupIsNoTeamSpace() {
      given().accept(ContentType.JSON).get("/api/ai-engines").then().statusCode(200).body("engines.provider",
            equalTo(List.of("copilot-cli")));
      given().accept(ContentType.JSON).header("Foundry-Team-Space", "foundry-admins").get("/api/ai-engines").then()
            .statusCode(403);
   }

   // S3_Un membre de claims-team ne voit pas l'endpoint OpenAI activé pour
   // payments-team seulement — AC-02
   @Test
   @TestSecurity(user = "claire", roles = "claims-team")
   void S3_aSpaceTheEndpointDoesNotServeDoesNotSeeIt() {
      given().accept(ContentType.JSON).get("/api/ai-engines").then().statusCode(200).body("engines.provider",
            equalTo(List.of("copilot-cli")));
   }

   // AC-02: the space the endpoint serves sees it, and uses it
   @Test
   @TestSecurity(user = "omar", roles = "openai-team")
   void S3_theSpaceTheEndpointServesSeesItAndUsesIt() {
      given().accept(ContentType.JSON).get("/api/ai-engines").then().statusCode(200)
            .body("engines.provider", equalTo(List.of("copilot-cli", "openai"))).body("chosen", equalTo("openai"));
   }

   // S4_Nadia voit l'appel IA de payments-team avec l'entrée, le skill, le
   // score et le modèle — AC-03: the value comes from the simulated endpoint,
   // and the call is in Nadia's usage
   @Test
   @Order(1)
   @TestSecurity(user = "omar", roles = "openai-team")
   void S4_anAiCallOfTheSpaceIsJournaled() {
      given().accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(PASTRY).toFile(), "application/yaml").when()
            .post("/api/proposals").then().statusCode(201).body(PRICE + ".value", equalTo("12.50"))
            .body(PRICE + ".origin", equalTo("ai openai gpt-4o-mini"));
   }

   @Test
   @Order(2)
   @TestSecurity(user = "nadia", roles = "foundry-admins")
   void S4_nadiaReadsTheCallWithItsInputSkillScoreAndModel() {
      JsonPath usage = given().accept(ContentType.JSON).get("/api/admin/ai-usage").then().statusCode(200)
            .body("days", equalTo(30)).body("providers.provider", hasItem("openai"))
            .body("latest.input", not(hasItem(containsString("12.50")))).extract().jsonPath();
      List<Map<String, Object>> calls = usage.getList("latest.findAll { it.teamSpace == 'openai-team' }");
      assertFalse(calls.isEmpty(), "no call of openai-team: " + usage.prettify());
      Map<String, Object> call = calls.get(0);
      assertEquals("openai", call.get("provider"));
      assertEquals("gpt-4o-mini", call.get("model"));
      assertEquals("gap-filling", call.get("skill"));
      assertEquals("1.00", call.get("score"));
      assertEquals("POST /pastry request.body.price (price)", call.get("input"));
   }

   // AC-03, §11 Audit: a call the journal cannot keep brings no AI value, and
   // the generation completes without it; a journal that cannot be read is
   // named, never a 500. The AI is asked again on request: the price written
   // by S4 would otherwise be taken again without any call (E1.7)
   @Test
   @Order(3)
   @TestSecurity(user = "omar", roles = {"openai-team", "foundry-admins"})
   void S6_aJournalThatCannotBeWrittenNorReadNeverFailsTheGenerationNorTheUsage() throws IOException {
      Path journal = Path.of("target/decisions", OpenAiSimulation.SPACE, "ai-calls.jsonl");
      Path aside = journal.resolveSibling("ai-calls.jsonl.aside");
      Files.move(journal, aside);
      Files.createDirectories(journal);
      try {
         given().accept(ContentType.JSON)
               .multiPart("contract", ReferenceDatasets.path(PASTRY).toFile(), "application/yaml")
               .multiPart("regenerateAi", "true").when().post("/api/proposals").then().statusCode(201)
               .body(PRICE + ".value", notNullValue()).body(PRICE + ".origin", not(startsWith("ai ")));
         given().accept(ContentType.JSON).get("/api/admin/ai-usage").then().statusCode(200).body("unreadable",
               equalTo(List.of(OpenAiSimulation.SPACE)));
      } finally {
         Files.delete(journal);
         Files.move(aside, journal);
      }
   }

   private static Map<String, Object> provider(JsonPath providers, String name) {
      Map<String, Object> found = providers.getMap("providers.find { it.provider == '" + name + "' }");
      if (found == null) {
         throw new AssertionError(name + " is not enabled: " + providers.prettify());
      }
      return found;
   }
}
