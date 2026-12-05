package io.github.qa.foundry.app.teammemory;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.empty;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasItem;
import static org.hamcrest.Matchers.not;
import static org.hamcrest.Matchers.startsWith;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.app.github.GitHubSimulation;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import io.restassured.response.Response;
import java.io.IOException;
import java.net.URISyntaxException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import org.eclipse.microprofile.config.inject.ConfigProperty;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;

/**
 * The memory of a team space (E4.2, PRD H1) through the HTTP resources, the use
 * cases, the memory journal written under {@code target/decisions}, the team
 * folder read on disk ({@code src/test/resources/team-spaces/payments-qa-team},
 * never written) and the GitHub adapter, against GitHub simulated by the shared
 * Microcks in a container ({@link GitHubSimulation}, PRD §11 Tests). A value
 * corrected three times is proposed; its promotion leaves only as a pull
 * request adding one line to {@code .foundry/memory/customers.yaml}; a promoted
 * file answers at rank 4 of §9; a discarded value is never proposed again.
 * Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "claire", roles = "payments-qa-team")
class TeamMemoryApiIT {
   private static final String CONTRACT = "memory/customer-api.yaml";
   private static final String PATH = "request.body.customer.id";
   private static final String VALUES = "items.find { it.operation == 'POST /customers' }.values";

   @ConfigProperty(name = "foundry.decisions.directory")
   String decisions;

   @BeforeEach
   void forgetWhatWasLearned() throws IOException {
      Files.deleteIfExists(Path.of(decisions, "payments-qa-team", "memory.jsonl"));
      Files.deleteIfExists(Path.of(decisions, "payments-qa-team", "memory-discards.jsonl"));
      Files.deleteIfExists(Path.of(decisions, "claims-team", "memory.jsonl"));
   }

   // AC-02, §9 rank 4 — a field the contract, the Gherkin and the dictionaries
   // leave open takes a value of the promoted memory file, which it cites
   @Test
   void aPromotedMemoryFileAnswersAtRankFourAndIsCited() {
      generated().then().statusCode(201)
            .body(VALUES + ".find { it.path == '" + PATH + "' }.origin", equalTo("memory customers.yaml"))
            .body(VALUES + ".find { it.path == '" + PATH + "' }.value", equalTo("\"CUS-10001\""));
   }

   // AC-01 — a value corrected three times is proposed with its three
   // confirmations; the promoted file is listed
   @Test
   void AC01_aValueCorrectedThreeTimesIsProposedWithItsConfirmations() {
      correctThreeTimes("CUS-20931");

      given().accept(ContentType.JSON).when().get("/api/team-memory").then().statusCode(200)
            .body("proposed", equalTo(List.of(proposed("CUS-20931", 3)))).body("threshold", equalTo(3))
            .body("promoted.file", equalTo(List.of("customers.yaml")))
            .body("promoted.field", equalTo(List.of("customer.id"))).body("promoted.values", equalTo(List.of(1)));
   }

   // AC-02 — promoting the value previews one added line, then opens a pull
   // request of .foundry/memory/customers.yaml in GitHub
   @Test
   void AC02_promotingTheValueOpensAPullRequestAddingOneLineToTheMemoryFile() {
      correctThreeTimes("CUS-20931");

      memory("preview", promotion("CUS-20931")).then().statusCode(200)
            .body("path", equalTo(".foundry/memory/customers.yaml")).body("addedLines", equalTo(1))
            .body("removedLines", equalTo(0))
            .body("diff.findAll { it.kind != 'UNCHANGED' }",
                  equalTo(List.of(Map.of("kind", "ADDED", "text", "  - CUS-20931"))))
            .body("title", equalTo("Modifier .foundry/memory/customers.yaml"))
            .body("branch", startsWith("foundry/customers-"));

      memory("pull-request", opened(promotion("CUS-20931"), "payments/order-api")).then().statusCode(201)
            .header("Location", "https://github.com/payments/order-api/pull/44")
            .body("address", equalTo("https://github.com/payments/order-api/pull/44"))
            .body("branch", startsWith("foundry/customers-"));
   }

   // AC-03 — a discarded value is no longer proposed, even after a fourth
   // correction, and can neither be discarded nor promoted again
   @Test
   void AC03_aDiscardedValueIsNeverProposedAgain() {
      correctThreeTimes("CUS-00000");

      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("field", "customer.id", "value", "CUS-00000")).when().post("/api/team-memory/discard").then()
            .statusCode(200).body("proposed", empty());
      correct(generated(), "CUS-00000");

      given().accept(ContentType.JSON).when().get("/api/team-memory").then().statusCode(200).body("proposed", empty());
      discard(Map.of("field", "customer.id", "value", "CUS-00000")).then().statusCode(404).body("reason",
            equalTo("LearnedValueNotFound"));
      long callsBefore = GitHubSimulation.settledCalls();
      memory("pull-request", opened(promotion("CUS-00000"), "payments/order-api")).then().statusCode(404).body("reason",
            equalTo("LearnedValueNotFound"));
      assertEquals(callsBefore, GitHubSimulation.settledCalls(), "no call reaches GitHub");
   }

   // A team space whose discards reached their bound gets a clear refusal, in
   // its language, and the value stays proposed: no other discard is forgotten
   @Test
   void aDiscardBeyondTheBoundOfTheDiscardsIsRefusedClearly() throws IOException {
      correctThreeTimes("CUS-30000");
      Path discards = Files.createDirectories(Path.of(decisions, "payments-qa-team")).resolve("memory-discards.jsonl");
      String line = "{\"field\":\"order.id\",\"value\":\"ORD-1\",\"verdict\":\"DISCARDED\",\"proposal\":\"\"}\n";
      Files.writeString(discards, line.repeat(16 * 1024 * 1024 / line.length() + 1));
      try {
         given().accept(ContentType.JSON).contentType(ContentType.JSON).header("Accept-Language", "fr")
               .body(promotion("CUS-30000")).when().post("/api/team-memory/discard").then().statusCode(409)
               .body("reason", equalTo("TeamMemoryFull"))
               .body("message", startsWith("payments-qa-team a écarté autant de valeurs que sa mémoire en garde"));
         given().accept(ContentType.JSON).when().get("/api/team-memory").then().statusCode(200).body("proposed.value",
               hasItem("CUS-30000"));
      } finally {
         Files.deleteIfExists(discards);
      }
   }

   // §11 Isolation — another team space neither sees, promotes nor discards
   // the values payments-qa-team learned
   @Test
   @TestSecurity(user = "karim", roles = "claims-team")
   void anotherTeamSpaceNeitherSeesNorPromotesTheValuesOfThisOne() throws IOException {
      Path journal = Path.of(decisions, "payments-qa-team", "memory.jsonl");
      Files.createDirectories(journal.getParent());
      Files.writeString(journal,
            java.util.stream.IntStream.range(1, 4)
                  .mapToObj(proposal -> "{\"field\":\"customer.id\",\"value\":\"CUS-20931\",\"verdict\":\"CONFIRMED\","
                        + "\"proposal\":\"p" + proposal + "\",\"author\":\"claire\",\"at\":\"2026-12-04T09:00:00Z\"}\n")
                  .collect(java.util.stream.Collectors.joining()));

      given().accept(ContentType.JSON).when().get("/api/team-memory").then().statusCode(200).body("proposed", empty());
      memory("preview", promotion("CUS-20931")).then().statusCode(404).body("reason", equalTo("LearnedValueNotFound"));
      discard(promotion("CUS-20931")).then().statusCode(404).body("reason", equalTo("LearnedValueNotFound"));
   }

   // Untrusted input: no body, a field out of bounds, a value shaped as a token
   // name no proposed value, never a server error
   @Test
   void inputThatNamesNoProposedValueIsNotFoundNeverAServerError() {
      given().accept(ContentType.JSON).contentType(ContentType.JSON).when().post("/api/team-memory/discard").then()
            .statusCode(404).body("reason", equalTo("LearnedValueNotFound"));
      given().accept(ContentType.JSON).contentType(ContentType.JSON).when().post("/api/team-folder/memory/preview")
            .then().statusCode(404).body("reason", equalTo("LearnedValueNotFound"));
      discard(Map.of("field", "a".repeat(129), "value", "CUS-20931")).then().statusCode(404);
      discard(Map.of("field", "customer.id;rm", "value", "CUS-20931")).then().statusCode(404);
      memory("preview", Map.of("field", "customer.id", "value", "ghp_" + "a".repeat(36))).then().statusCode(404)
            .body("reason", equalTo("LearnedValueNotFound"));
   }

   // §11 Données — a secret or a masked value corrected three times is never
   // learned, so never proposed
   @Test
   void aSecretOrMaskedValueIsNeverLearned() {
      correctThreeTimes("***");
      correctThreeTimes("ghp_" + "b".repeat(36));

      given().accept(ContentType.JSON).when().get("/api/team-memory").then().statusCode(200)
            .body("proposed.value", not(hasItem("***"))).body("proposed", empty());
   }

   private static void correctThreeTimes(String value) {
      for (int time = 0; time < 3; time++) {
         correct(generated(), value);
      }
   }

   private static void correct(Response generated, String value) {
      JsonPath review = generated.then().statusCode(201).extract().jsonPath();
      String item = review.getString("items.find { it.operation == 'POST /customers' && it.values.find { it.path == '"
            + PATH + "' } != null }.itemName");
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", "POST /customers", "itemName", item, "path", PATH, "value", value)).when()
            .post("/api/proposals/{id}/items/correct", review.getString("proposalId")).then().statusCode(200);
   }

   private static Response generated() {
      return given().accept(ContentType.JSON).multiPart("contract", resource().toFile(), "application/yaml").when()
            .post("/api/proposals");
   }

   private static Map<String, Object> proposed(String value, int confirmations) {
      return Map.of("field", "customer.id", "value", value, "confirmations", confirmations);
   }

   private static Map<String, String> promotion(String value) {
      return Map.of("field", "customer.id", "value", value);
   }

   private static Map<String, String> opened(Map<String, String> promotion, String repository) {
      Map<String, String> body = new HashMap<>(promotion);
      body.put("forge", "github");
      body.put("repository", repository);
      body.put("base", "main");
      return body;
   }

   private static Response discard(Map<String, String> body) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON).contentType(ContentType.JSON).body(body)
            .when().post("/api/team-memory/discard");
   }

   private static Response memory(String action, Map<String, String> body) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON).contentType(ContentType.JSON).body(body)
            .when().post("/api/team-folder/memory/" + action);
   }

   private static Path resource() {
      try {
         return Path.of(TeamMemoryApiIT.class.getClassLoader().getResource(CONTRACT).toURI());
      } catch (URISyntaxException e) {
         throw new IllegalStateException(e);
      }
   }
}
