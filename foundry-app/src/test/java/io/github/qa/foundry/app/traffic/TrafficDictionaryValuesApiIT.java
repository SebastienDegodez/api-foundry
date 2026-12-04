package io.github.qa.foundry.app.traffic;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.empty;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.startsWith;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.response.Response;
import jakarta.inject.Inject;
import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;
import org.eclipse.microprofile.config.inject.ConfigProperty;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;

/**
 * The values observed in a team space's traffic proposed to its dictionaries
 * (E4.7; FR-407) through the HTTP resources, the use cases, a real protobuf
 * export to the OTLP receiver ({@link TrafficValuesSources}), the team folder
 * read on disk ({@code src/test/resources/team-spaces/values-team}, never
 * written) and the memory journal written under {@code target/decisions}. A
 * value observed in 12 calls is proposed with its count; its promotion is
 * previewed as a pull request adding one line to the dictionary; a discarded,
 * synthetic, masked, secret or credential value is never proposed. The pull
 * request a promotion opens goes through the team folder circuit whose GitHub
 * adapter is proven by the team folder and team memory tests.
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "values-team")
class TrafficDictionaryValuesApiIT {
   @Inject
   OtlpReceiver receiver;

   @ConfigProperty(name = "foundry.decisions.directory")
   String decisions;

   @BeforeEach
   void theCollectorExportedTheTrafficAndNothingWasDiscarded() throws IOException {
      TrafficValuesSources.exported(receiver.port());
      Files.deleteIfExists(Path.of(decisions, TrafficValuesSources.TEAM, "memory-discards.jsonl"));
   }

   // AC-01 — SHIPPED, seen in 12 calls, and DELAYED, in 2, are proposed to
   // order-status.csv with their counts; PAID (held), RETURNED (once), the
   // synthetic and the personal e-mails, the masked and the token statuses and
   // the password are not
   @Test
   void AC01_theValuesObservedInTheTrafficAreProposedWithTheirCounts() {
      given().accept(ContentType.JSON).when().get("/api/dictionary-proposals").then().statusCode(200)
            .body("proposed", equalTo(List.of(proposed("SHIPPED", 12), proposed("DELAYED", 2))))
            .body("threshold", equalTo(2));
   }

   // AC-02 — accepting SHIPPED previews the pull request adding the one line
   // SHIPPED to .foundry/dictionaries/order-status.csv
   @Test
   void AC02_acceptingAValuePreviewsAPullRequestAddingOneLineToTheDictionary() {
      promotion("preview", value("SHIPPED")).then().statusCode(200)
            .body("path", equalTo(".foundry/dictionaries/order-status.csv")).body("addedLines", equalTo(1))
            .body("removedLines", equalTo(0))
            .body("diff.findAll { it.kind != 'UNCHANGED' }",
                  equalTo(List.of(Map.of("kind", "ADDED", "text", "SHIPPED"))))
            .body("title", equalTo("Modifier .foundry/dictionaries/order-status.csv"))
            .body("branch", startsWith("foundry/order-status-"));
   }

   // AC-03, §11 Données — a discarded value is no longer proposed, nor
   // discarded or promoted again; a synthetic or personal value and a password
   // are never promoted
   @Test
   void AC03_aDiscardedOrSyntheticValueIsNeverProposed() {
      discard(value("DELAYED")).then().statusCode(200).body("proposed", equalTo(List.of(proposed("SHIPPED", 12))));

      given().accept(ContentType.JSON).when().get("/api/dictionary-proposals").then().statusCode(200).body("proposed",
            equalTo(List.of(proposed("SHIPPED", 12))));
      discard(value("DELAYED")).then().statusCode(404).body("reason", equalTo("ObservedValueNotFound"));
      promotion("preview", value("DELAYED")).then().statusCode(404).body("reason", equalTo("ObservedValueNotFound"));
      promotion("preview", Map.of("field", "customer.email", "value", "lea.durand@example.com")).then().statusCode(404)
            .body("reason", equalTo("ObservedValueNotFound"));
      promotion("preview", Map.of("field", "customer.email", "value", "alice.martin@gmail.com")).then().statusCode(404)
            .body("reason", equalTo("ObservedValueNotFound"));
      promotion("preview", Map.of("field", "user.password", "value", "Sup3r-Secret")).then().statusCode(404)
            .body("reason", equalTo("ObservedValueNotFound"));
   }

   // §11 Isolation — another team space neither sees nor promotes the values
   // of this one
   @Test
   @TestSecurity(user = "karim", roles = "claims-team")
   void anotherTeamSpaceNeitherSeesNorPromotesTheValuesOfThisOne() {
      given().accept(ContentType.JSON).when().get("/api/dictionary-proposals").then().statusCode(200).body("proposed",
            empty());
      promotion("preview", value("SHIPPED")).then().statusCode(404).body("reason", equalTo("ObservedValueNotFound"));
      discard(value("SHIPPED")).then().statusCode(404).body("reason", equalTo("ObservedValueNotFound"));
   }

   // Untrusted input: no body, a field out of bounds or of another shape, a
   // value shaped as a token name no proposed value, never a server error
   @Test
   void inputThatNamesNoProposedValueIsNotFoundNeverAServerError() {
      given().accept(ContentType.JSON).contentType(ContentType.JSON).when().post("/api/dictionary-proposals/discard")
            .then().statusCode(404).body("reason", equalTo("ObservedValueNotFound"));
      given().accept(ContentType.JSON).contentType(ContentType.JSON).when()
            .post("/api/team-folder/dictionary-value/preview").then().statusCode(404)
            .body("reason", equalTo("ObservedValueNotFound"));
      given().accept(ContentType.JSON).contentType(ContentType.JSON).when()
            .post("/api/team-folder/dictionary-value/pull-request").then().statusCode(404)
            .body("reason", equalTo("ObservedValueNotFound"));
      discard(Map.of("field", "a".repeat(129), "value", "SHIPPED")).then().statusCode(404);
      discard(Map.of("field", "order.status;rm", "value", "SHIPPED")).then().statusCode(404);
      promotion("preview", Map.of("field", "order.status", "value", TrafficValuesSources.TOKEN_STATUS)).then()
            .statusCode(404).body("reason", equalTo("ObservedValueNotFound"));
   }

   private static Map<String, Object> proposed(String value, int observations) {
      return Map.of("field", "order.status", "value", value, "observations", observations, "dictionary",
            "order-status.csv");
   }

   private static Map<String, String> value(String value) {
      return Map.of("field", "order.status", "value", value);
   }

   private static Response discard(Map<String, String> body) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON).contentType(ContentType.JSON).body(body)
            .when().post("/api/dictionary-proposals/discard");
   }

   private static Response promotion(String action, Map<String, String> body) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON).contentType(ContentType.JSON).body(body)
            .when().post("/api/team-folder/dictionary-value/" + action);
   }
}
