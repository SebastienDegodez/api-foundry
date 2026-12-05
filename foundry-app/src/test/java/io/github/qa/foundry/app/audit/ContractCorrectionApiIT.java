package io.github.qa.foundry.app.audit;

import static org.junit.jupiter.api.Assertions.assertTrue;
import java.net.URL;
import io.quarkus.test.common.http.TestHTTPResource;
import io.github.qa.foundry.app.shared.FoundryCliRun;
import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasItem;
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
import java.io.InputStream;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.security.NoSuchAlgorithmException;
import java.util.HexFormat;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * The correction of an audited contract through the HTTP resources (E1.9,
 * E1.15, E2.4), audit-team's repository being the primary source of Order API
 * 1.3: the use cases, the YAML editor that patches the original text, a real
 * Microcks in a container ({@link AuditSources}) and GitHub simulated by
 * Microcks ({@link GitHubSimulation}), whose JS dispatchers take the one file
 * {@code openapi.yaml} only with its six responses {@code 400} added, on the
 * branch {@code main} it was read from: a 201 proves what Foundry sent, and the
 * calls Microcks counts prove what it did not send. The Gherkin scenarios run
 * at the use-case level in foundry-application (contract-correction.feature).
 * Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = AuditSources.class, restrictToAnnotatedClass = true)
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "ines", roles = "audit-team")
class ContractCorrectionApiIT {
   @TestHTTPResource("/")
   URL index;

   private static final String TEAM_SPACE = "Foundry-Team-Space";

   // E2.4: the repository is audit-team's primary source (it designates none),
   // so the Microcks copy of Order API is its secondary: compared, never
   // corrected, its preview and its pull request refused before GitHub is asked
   // (the correction of a Microcks primary: FlowBindingApiIT)
   @Test
   void theMicrocksCopyIsASecondarySourceAndIsNeverCorrected() {
      String contract = key(audit(), "microcks");
      long callsBefore = GitHubSimulation.settledCalls();

      given().queryParam("contract", contract).get("/api/audits/correction").then().statusCode(409)
            .body("reason", equalTo("ContractIsSecondarySource"))
            .body("message", equalTo("microcks:Order API-1.3.yaml is a secondary source: Foundry compares it with "
                  + "its primary source git:openapi.yaml and never changes it"));
      given().header("Accept-Language", "fr").queryParam("contract", contract).queryParam("digest", "any")
            .post("/api/audits/correction/pull-request").then().statusCode(409)
            .body("reason", equalTo("ContractIsSecondarySource"))
            .body("message", equalTo("microcks:Order API-1.3.yaml est une source secondaire : Foundry la compare à "
                  + "sa source primaire git:openapi.yaml et ne la modifie jamais"));

      assertEquals(callsBefore, GitHubSimulation.settledCalls(), "no call reaches GitHub");
   }

   // E2.4: the contract of the team's repository goes back to that repository
   // and branch only, in one pull request that GitHub checks file by file
   @Test
   void theRepositoryContractOpensItsPullRequestOnTheBranchItWasReadFrom() {
      String contract = key(audit(), "git");

      JsonPath preview = given().queryParam("contract", contract).get("/api/audits/correction").then().statusCode(200)
            .body("revised", equalTo(read("audit/openapi.corrected.yaml")))
            .body("digest",
                  equalTo(sha256(
                        "github\npayments/order-api\nmain\nopenapi.yaml\n" + read("audit/openapi.corrected.yaml"))))
            .body("source", equalTo("git")).body("path", equalTo("openapi.yaml"))
            .body("target.repository", equalTo("payments/order-api")).body("target.base", equalTo("main"))
            .body("target.forge", equalTo("github")).body("deliverable", equalTo(true)).body("addedLines", equalTo(12))
            .body("removedLines", equalTo(0)).body("corrected", equalTo(6))
            .body("branch", startsWith("foundry/openapi-"))
            .body("title", equalTo("foundry: fix the audit findings of openapi.yaml"))
            .body("body", startsWith("Microcks Foundry proposes this minimal patch of `openapi.yaml` after its audit,"
                  + " asked for by ines."))
            .extract().jsonPath();

      open(contract, preview.getString("digest")).then().statusCode(201)
            .header("Location", "https://github.com/payments/order-api/pull/44")
            .body("address", equalTo("https://github.com/payments/order-api/pull/44"))
            .body("branch", equalTo(preview.getString("branch")));

      // E1.13: the opening is journaled, so that the overview lists it (zone 8)
      given().get("/api/decisions").then().statusCode(200)
            .body("entries.findAll { it.decision == 'pull_request_opened' }.reason",
                  hasItem("https://github.com/payments/order-api/pull/44"))
            .body("entries.find { it.decision == 'pull_request_opened' }.operation", equalTo("contract correction"))
            .body("entries.find { it.decision == 'pull_request_opened' }.itemName", equalTo("openapi.yaml"))
            .body("entries.find { it.decision == 'pull_request_opened' }.reviewer", equalTo("ines"));
   }

   // E1.15: a line pushed to main between the preview and the pull request
   // changes the fixed contract, so the patch Inès read is not the one that
   // would open: refused, and the refused request only reads, like a preview
   @Test
   void aContractChangedOnMainSinceThePreviewOpensNoPullRequest() {
      String contract = key(audit(), "git");
      String digest = preview(contract).getString("digest");
      try {
         push("Review Order API on main");
         long before = GitHubSimulation.settledCalls();
         assertEquals(false, digest.equals(preview(contract).getString("digest")));
         long previewed = GitHubSimulation.settledCalls();

         given().header("Accept-Language", "fr").queryParam("contract", contract).queryParam("digest", digest)
               .post("/api/audits/correction/pull-request").then().statusCode(409)
               .body("reason", equalTo("ContractCorrectionOutdated"))
               .body("message", equalTo("la version corrigée de git:openapi.yaml a changé depuis votre "
                     + "prévisualisation : rien n'est ouvert, prévisualisez-la de nouveau"));

         assertEquals(previewed - before, GitHubSimulation.settledCalls() - previewed, "it reads, it never writes");
      } finally {
         push("Revert Order API on main");
      }
   }

   // E1.15: the digest binds the corrected text to the repository, branch and
   // file path its pull request targets: the digest of the text alone, as a
   // preview for
   // another target would show it, opens nothing; a request naming no digest
   // is malformed
   @Test
   void aDigestOfTheTextAloneOrNoDigestOpensNoPullRequest() {
      String contract = key(audit(), "git");
      preview(contract);

      open(contract, sha256(read("audit/openapi.corrected.yaml"))).then().statusCode(409).body("reason",
            equalTo("ContractCorrectionOutdated"));
      long refused = GitHubSimulation.settledCalls();
      given().header("Accept-Language", "fr").queryParam("contract", contract)
            .post("/api/audits/correction/pull-request").then().statusCode(400)
            .body("reason", equalTo("PreviewDigestMissing"))
            .body("message", equalTo("la requête ne nomme aucune empreinte de la prévisualisation qu'elle ouvre : "
                  + "prévisualisez, puis ouvrez la PR depuis cette prévisualisation"));
      given().queryParam("contract", contract).queryParam("digest", " ").post("/api/audits/correction/pull-request")
            .then().statusCode(400).body("reason", equalTo("PreviewDigestMissing"));

      assertEquals(refused, GitHubSimulation.settledCalls(), "a request without digest asks nothing");
   }

   // E1.15: a push that lands on main while the pull request opens leaves the
   // contract Foundry read behind: GitHub's base no longer holds it, nothing is
   // written, and the lines merged since are never reverted
   @Test
   void aPushLandingOnMainWhileThePullRequestOpensWritesNothing() {
      String contract = key(audit(), "git");
      String digest = preview(contract).getString("digest");
      long before = GitHubSimulation.settledCalls();
      open(contract, digest).then().statusCode(201);
      long opened = GitHubSimulation.settledCalls();
      try {
         push("Push to main while the pull request opens");
         long pushed = GitHubSimulation.settledCalls();

         open(contract, digest).then().statusCode(409).body("reason", equalTo("TeamFolderOutdated"));

         assertEquals(opened - before - 4, GitHubSimulation.settledCalls() - pushed,
               "every read of an opened pull request, none of its four writes");
      } finally {
         push("Revert Order API on main");
      }
   }

   // §11 Isolation: another team space finds no audit to correct, and GitHub
   // is never asked
   @Test
   @TestSecurity(user = "karim", roles = {"audit-team", "claims-team"})
   void anotherTeamSpaceCorrectsNothingAndReachesNoRepository() {
      String contract = key(
            given().header(TEAM_SPACE, "audit-team").post("/api/audits").then().statusCode(200).extract().jsonPath(),
            "git");
      long callsBefore = GitHubSimulation.settledCalls();

      given().header(TEAM_SPACE, "claims-team").header("Accept-Language", "fr").queryParam("contract", contract)
            .get("/api/audits/correction").then().statusCode(404).body("reason", equalTo("ContractAuditNotFound"));
      given().header(TEAM_SPACE, "claims-team").queryParam("contract", contract).queryParam("digest", "any")
            .post("/api/audits/correction/pull-request").then().statusCode(404)
            .body("reason", equalTo("ContractAuditNotFound"));

      assertEquals(callsBefore, GitHubSimulation.settledCalls(), "no call reaches GitHub");
   }

   private static JsonPath preview(String contract) {
      return given().queryParam("contract", contract).get("/api/audits/correction").then().statusCode(200).extract()
            .jsonPath();
   }

   private static Response open(String contract, String digest) {
      return given().queryParam("contract", contract).queryParam("digest", digest)
            .post("/api/audits/correction/pull-request");
   }

   /** Another person pushes to main, on GitHub simulated by Microcks. */
   private static void push(String message) {
      given().urlEncodingEnabled(false).contentType(ContentType.JSON).body(Map.of("message", message, "branch", "main"))
            .put(GitHubSimulation.url() + "/repos/payments/order-api/contents/openapi.yaml").then().statusCode(200);
   }

   private static String sha256(String text) {
      try {
         return HexFormat.of()
               .formatHex(MessageDigest.getInstance("SHA-256").digest(text.getBytes(StandardCharsets.UTF_8)));
      } catch (NoSuchAlgorithmException everyJavaPlatformHasIt) {
         throw new IllegalStateException(everyJavaPlatformHasIt);
      }
   }

   private static String read(String resource) {
      try (InputStream text = ContractCorrectionApiIT.class.getClassLoader().getResourceAsStream(resource)) {
         return new String(text.readAllBytes(), StandardCharsets.UTF_8);
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   private static JsonPath audit() {
      return given().post("/api/audits").then().statusCode(200).extract().jsonPath();
   }

   private static String key(JsonPath overview, String source) {
      return overview.getString("contracts.find { it.apiName == 'Order API' && it.source == '" + source + "' }.key");
   }

   // E5.4: the CLI previews the same correction, opens its pull request with
   // --open, and a secondary source ends with 1 and its reason
   @Test
   void theCliPreviewsTheCorrectionThenOpensItsPullRequest() {
      JsonPath overview = audit();
      String contract = key(overview, "git");

      FoundryCliRun previewed = FoundryCliRun.of(index, "correction", "--contract", contract);
      FoundryCliRun opened = FoundryCliRun.of(index, "correction", "--contract", contract, "--open");
      FoundryCliRun secondary = FoundryCliRun.of(index, "correction", "--contract", key(overview, "microcks"));

      assertEquals(0, previewed.exitCode(), previewed.errors());
      assertTrue(previewed.output().startsWith(contract + " (Order API 1.3): 6 findings corrected, +12 -0\n"),
            previewed.output());
      assertTrue(
            previewed.output().contains("Pull request onto github payments/order-api main, branch foundry/openapi-"),
            previewed.output());
      assertTrue(
            previewed.output()
                  .endsWith("foundry correction --contract " + contract + " --open opens its pull request.\n"),
            previewed.output());
      assertEquals(0, opened.exitCode(), opened.errors());
      assertTrue(
            opened.output().contains(
                  "Pull request opened: https://github.com/payments/order-api/pull/44 (branch " + "foundry/openapi-"),
            opened.output());
      assertEquals(1, secondary.exitCode(), secondary.errors());
      assertTrue(secondary.errors().contains("is a secondary source"), secondary.errors());
   }

}
