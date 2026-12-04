package io.github.qa.foundry.app.teamfolder;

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
 * Editing the team folder (E5.3, FR-503) through the HTTP resources, the use
 * cases, the team folder read on disk
 * ({@code src/test/resources/team-spaces/payments-qa-team}, never written) and
 * the GitHub adapter, against GitHub simulated by the shared Microcks in a
 * container ({@link GitHubSimulation}, PRD §11 Tests). The simulation takes the
 * one file {@code .foundry/config.yaml} only when its confidence threshold
 * alone went from 0.80 to 0.90, in a commit and a pull request titled «
 * Modifier .foundry/config.yaml »: a 201 proves what Foundry sent. The calls
 * Microcks counts prove what Foundry did not send. Needs Docker
 * (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "claire", roles = "payments-qa-team")
class TeamFolderEditingApiIT {
   private static final String PASTRY_NAMES = "name\nMillefeuille\nEclair\nReligieuse\n";
   private static final String POSTAL_CODES = "address.zip\n75001\n75011\n59140\n69002\n13001\n33000\n31000\n44000\n"
         + "67000\n06000\n35000\n34000\n";

   // Walking skeleton of S1_Claire ajoute Paris-Brest à pastry-names.csv et la
   // prévisualisation de PR ne modifie que cette ligne
   // AC-01 — Édition d'un dictionnaire: the team folder as it is, then the
   // preview of Paris-Brest added to pastry-names.csv changes that line only
   @Test
   void S1_addingParisBrestPreviewsAPullRequestThatAddsThatLineOnly() {
      given().accept(ContentType.JSON).when().get("/api/team-folder").then().statusCode(200)
            .body("dictionaries.name", equalTo(List.of("iban-fr.csv", "pastry-names.csv", "postal-codes-fr.csv")))
            .body("dictionaries.find { it.name == 'pastry-names.csv' }.field", equalTo("name"))
            .body("dictionaries.find { it.name == 'pastry-names.csv' }.values", equalTo(3))
            .body("dictionaries.find { it.name == 'pastry-names.csv' }.text", equalTo(PASTRY_NAMES))
            .body("confidenceThreshold", equalTo("0.80")).body("confidenceThresholdValid", equalTo(true))
            .body("repositories", equalTo(List.of(Map.of("forge", "github", "name", "payments/order-api"))));

      preview("dictionaries/pastry-names.csv", Map.of("text", PASTRY_NAMES + "Paris-Brest\n")).then().statusCode(200)
            .body("path", equalTo(".foundry/dictionaries/pastry-names.csv")).body("addedLines", equalTo(1))
            .body("removedLines", equalTo(0))
            .body("diff",
                  equalTo(List.of(line("UNCHANGED", "name"), line("UNCHANGED", "Millefeuille"),
                        line("UNCHANGED", "Eclair"), line("UNCHANGED", "Religieuse"), line("ADDED", "Paris-Brest"))))
            .body("title", equalTo("Modifier .foundry/dictionaries/pastry-names.csv"))
            .body("body", equalTo("Modifié dans Foundry par claire : 1 ligne ajoutée, aucune retirée."))
            .body("branch", startsWith("foundry/pastry-names-"));
   }

   // AC-02 — Édition du seuil: 0.80 to 0.90 opens a pull request of
   // .foundry/config.yaml in GitHub, the simulation checking its one file
   @Test
   void S2_raisingTheThresholdTo090OpensAPullRequestOfTheTeamConfiguration() {
      preview("confidence-threshold", Map.of("threshold", "0.90")).then().statusCode(200)
            .body("path", equalTo(".foundry/config.yaml")).body("removedLines", equalTo(1))
            .body("addedLines", equalTo(1)).body("diff.findAll { it.kind != 'UNCHANGED' }", equalTo(
                  List.of(line("REMOVED", "confidenceThreshold: 0.80"), line("ADDED", "confidenceThreshold: 0.90"))));

      open("confidence-threshold", Map.of("threshold", "0.90", "repository", "payments/order-api", "base", "main"))
            .then().statusCode(201).header("Location", "https://github.com/payments/order-api/pull/43")
            .body("address", equalTo("https://github.com/payments/order-api/pull/43"))
            .body("branch", startsWith("foundry/config-"));
   }

   // AC-03 — Édition invalide refusée: an empty line 14 is named, and no pull
   // request is prepared: nothing reaches GitHub
   @Test
   void S3_anEmptyLineIsRefusedWithItsNumberAndNothingReachesGitHub() {
      String edited = POSTAL_CODES + "\n75002\n";
      preview("dictionaries/postal-codes-fr.csv", Map.of("text", edited)).then().statusCode(422)
            .body("reason", equalTo("DictionaryLineEmpty"))
            .body("message", equalTo("ligne vide en 14 dans le dictionnaire postal-codes-fr.csv"));
      long callsBefore = GitHubSimulation.settledCalls();

      open("dictionaries/postal-codes-fr.csv",
            Map.of("text", edited, "repository", "payments/order-api", "base", "main")).then().statusCode(422)
            .body("reason", equalTo("DictionaryLineEmpty"));

      assertEquals(callsBefore, GitHubSimulation.settledCalls(), "no call reaches GitHub");
   }

   // §11 Isolation: a dictionary of another team space is not found, like an
   // absent one; a repository the team space does not allow is not reached
   @Test
   void anotherTeamsDictionaryIsNotFoundAndAnotherRepositoryIsNotReached() {
      preview("dictionaries/vat-numbers.yaml", Map.of("text", "vatNumber:\n  - FR40303265045\n")).then().statusCode(404)
            .body("reason", equalTo("DictionaryNotFound"))
            .body("message", equalTo("dictionnaire vat-numbers.yaml introuvable dans .foundry/dictionaries"));
      preview("dictionaries/..%2F..%2Fpayments-team%2F.foundry%2Fdictionaries%2Fpastry-names.csv",
            Map.of("text", PASTRY_NAMES)).then().statusCode(404).body("reason", equalTo("DictionaryNotFound"));
      long callsBefore = GitHubSimulation.settledCalls();

      open("confidence-threshold", Map.of("threshold", "0.90", "repository", "claims/claims-api", "base", "main"))
            .then().statusCode(404).body("reason", equalTo("ForgeRepositoryNotFound"));

      assertEquals(callsBefore, GitHubSimulation.settledCalls(), "no call reaches GitHub");
   }

   // The change was computed from Foundry's copy of .foundry/: a base holding
   // another config.yaml, or none, would see the lines merged since reverted,
   // so nothing is written
   @Test
   void aBaseThatNoLongerHoldsTheFileAsFoundryReadItIsRefused() {
      open("confidence-threshold", Map.of("threshold", "0.90", "repository", "payments/order-api", "base", "outdated"))
            .then().statusCode(409).body("reason", equalTo("TeamFolderOutdated"))
            .body("message", equalTo(
                  ".foundry/config.yaml a changé sur outdated de payments/order-api depuis que Foundry l'a lu : rien "
                        + "n'est ouvert, modifiez-le de nouveau une fois la copie de Foundry à jour"));
      open("confidence-threshold", Map.of("threshold", "0.90", "repository", "payments/order-api", "base", "bare"))
            .then().statusCode(409).body("reason", equalTo("TeamFolderOutdated"));
   }

   // A name that names no file is not found, like any other
   @Test
   void aBlankDictionaryNameIsNotFound() {
      preview("dictionaries/%20", Map.of("text", PASTRY_NAMES)).then().statusCode(404).body("reason",
            equalTo("DictionaryNotFound"));
   }

   // A threshold out of [0, 1] or with three decimals, an edit that changes
   // nothing, a dictionary a generation could not read: refused, named
   @Test
   void editsAGenerationCouldNotReadAreRefused() {
      preview("confidence-threshold", Map.of("threshold", "1.5")).then().statusCode(422)
            .body("reason", equalTo("ConfidenceThresholdInvalid")).body("message",
                  equalTo("seuil de confiance 1.5 invalide : un nombre décimal de 0 à 1, avec au plus deux décimales"));
      preview("confidence-threshold", Map.of("threshold", "0.905")).then().statusCode(422).body("reason",
            equalTo("ConfidenceThresholdInvalid"));
      preview("confidence-threshold", Map.of("threshold", "0.8")).then().statusCode(422)
            .body("reason", equalTo("TeamFolderUnchanged"))
            .body("message", equalTo("rien ne change dans .foundry/config.yaml"));
      preview("dictionaries/pastry-names.csv", Map.of("text", PASTRY_NAMES + "Paris, Brest\n")).then().statusCode(422)
            .body("reason", equalTo("DictionaryNotReadable"));
   }

   private static Map<String, String> line(String kind, String text) {
      return Map.of("kind", kind, "text", text);
   }

   private static Response preview(String path, Map<String, String> body) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON).contentType(ContentType.JSON).body(body)
            .urlEncodingEnabled(false).when().post("/api/team-folder/" + path + "/preview");
   }

   private static Response open(String path, Map<String, String> body) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON).contentType(ContentType.JSON).body(body)
            .when().post("/api/team-folder/" + path + "/pull-request");
   }
}
