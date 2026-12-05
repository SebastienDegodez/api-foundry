package io.github.qa.foundry.app.settings;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.startsWith;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.app.github.GitHubSimulation;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.response.Response;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * The settings of a space (PRD §19 Settings zones 4 and 5, §10, §11 Données)
 * through the HTTP resources, the use cases, the team folder read on disk
 * ({@code src/test/resources/team-spaces/payments-qa-team}, never written) and
 * the GitHub adapter, against GitHub simulated by the shared Microcks in a
 * container ({@link GitHubSimulation}, PRD §11 Tests). The simulation takes the
 * one file {@code .foundry/config.yaml} only when the block
 * {@code traffic: retentionDays: 14} alone was added at its end: a 201 proves
 * what Foundry sent; the calls Microcks counts prove what it did not send.
 * Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "claire", roles = "payments-qa-team")
class SpaceSettingsApiIT {

   // AC-01 — Zones 3 à 6 affichées: the language and the retention of the
   // space, with the bounds of the retention
   @Test
   void AC01_theSettingsShowTheLanguageOfThePullRequestsAndTheRetention() {
      given().accept(ContentType.JSON).when().get("/api/team-folder/settings").then().statusCode(200)
            .body("language", equalTo("fr")).body("languageValid", equalTo(true)).body("retentionDays", equalTo("7"))
            .body("retentionValid", equalTo(true)).body("retentionMinimum", equalTo(1))
            .body("retentionMaximum", equalTo(30));
   }

   // AC-02 — Changement en PR: 7 → 14 days previewed as the pull request of
   // config.yaml, then opened in GitHub, the simulation checking its one file
   @Test
   void AC02_aRetentionOf14DaysIsPreviewedThenOpenedAsAPullRequestOfTheTeamConfiguration() {
      preview(Map.of("retentionDays", "14")).then().statusCode(200).body("path", equalTo(".foundry/config.yaml"))
            .body("addedLines", equalTo(2)).body("removedLines", equalTo(0))
            .body("diff.findAll { it.kind != 'UNCHANGED' }",
                  equalTo(List.of(line("ADDED", "traffic:"), line("ADDED", "  retentionDays: 14"))))
            .body("title", equalTo("Modifier .foundry/config.yaml"))
            .body("body", equalTo("Modifié dans Foundry par claire : 2 lignes ajoutées, aucune retirée."))
            .body("branch", startsWith("foundry/config-"));

      open(Map.of("retentionDays", "14", "repository", "payments/order-api", "base", "main")).then().statusCode(201)
            .header("Location", "https://github.com/payments/order-api/pull/43")
            .body("address", equalTo("https://github.com/payments/order-api/pull/43"))
            .body("branch", startsWith("foundry/config-"));
   }

   // AC-03 — Valeur refusée: 45 days is refused naming the bound of 30 days,
   // and nothing reaches GitHub
   @Test
   void AC03_aRetentionOutOfItsBoundsIsRefusedNamingTheBoundAndNothingReachesGitHub() {
      preview(Map.of("retentionDays", "45")).then().statusCode(422).body("reason", equalTo("RetentionDaysInvalid"))
            .body("message", equalTo("rétention de 45 jours refusée : au plus 30 jours"));
      long callsBefore = GitHubSimulation.settledCalls();

      open(Map.of("retentionDays", "0", "repository", "payments/order-api", "base", "main")).then().statusCode(422)
            .body("reason", equalTo("RetentionDaysInvalid"))
            .body("message", equalTo("rétention de 0 jours refusée : au moins 1 jour"));
      open(Map.of("language", "de", "repository", "payments/order-api", "base", "main")).then().statusCode(422)
            .body("reason", equalTo("PrLanguageNotSupported"));

      assertEquals(callsBefore, GitHubSimulation.settledCalls(), "no call reaches GitHub");
   }

   // Untrusted input: what is not a number of days, or no body at all, is a
   // refusal, never a server error
   @Test
   void whatIsNotANumberOfDaysOrNoBodyIsRefusedNeverAServerError() {
      preview(Map.of("retentionDays", "two weeks")).then().statusCode(422)
            .body("reason", equalTo("RetentionDaysInvalid"))
            .body("message", equalTo("rétention « two weeks » refusée : un nombre entier de jours de 1 à 30"));
      given().contentType(ContentType.JSON).header("Accept-Language", "fr").when()
            .post("/api/team-folder/settings/preview").then().statusCode(422)
            .body("reason", equalTo("TeamFolderUnchanged"));
   }

   private static Response preview(Map<String, String> body) {
      return given().contentType(ContentType.JSON).header("Accept-Language", "fr").body(body).when()
            .post("/api/team-folder/settings/preview");
   }

   private static Response open(Map<String, String> body) {
      return given().contentType(ContentType.JSON).header("Accept-Language", "fr").body(body).when()
            .post("/api/team-folder/settings/pull-request");
   }

   private static Map<String, String> line(String kind, String text) {
      return Map.of("kind", kind, "text", text);
   }
}
