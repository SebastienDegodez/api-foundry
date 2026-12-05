package io.github.qa.foundry.app.github;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.containsString;
import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import io.restassured.response.Response;
import jakarta.inject.Inject;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.UUID;
import org.junit.jupiter.api.Test;

/**
 * Reading a contract and opening a pull request in GitHub (E1.1, E1.5) through
 * the HTTP resources, the use cases and the GitHub adapter, against GitHub
 * simulated by the shared Microcks in a container ({@link GitHubSimulation},
 * PRD §11 Tests). The simulation checks every write (the token's repository and
 * permissions, the tree's files, the commit's tree, parents and title, the
 * branch foundry/order-api-1.3-&lt;proposal&gt;, the pull request's title,
 * body, head and base): a 201 proves what Foundry sent. The calls Microcks
 * counts prove what Foundry did not send.
 * <p>
 * A team space reaches only the repositories its {@code .foundry/config.yaml}
 * names and an administrator bound to it ({@code foundry.github.team-bindings},
 * §11 Isolation), deny by default. claims-team, which allows claims/claims-api,
 * can neither read a contract in payments/order-api, nor generate from it, nor
 * open a pull request into it; qa-team, which names no repository, reaches
 * none; squatter-team, which names payments/order-api with no binding, reaches
 * it no more. Each is answered as a file or a repository Foundry does not
 * reach, so the answer never tells whether the repository exists, and nothing
 * reaches GitHub. Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "karim", roles = "payments-team")
class GitHubRepositoriesApiIT {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final String ORDER_API = "payments/order-api";
   private static final String EXAMPLES_FILE = "examples/order-api-1.3.examples.yaml";
   private static final String TITLE = "foundry: examples for Order API 1.3";
   private static final String BODY = "Exemples relus par Karim.";
   private static final String EXAMPLES = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n"
         + "  name: Order API\n  version: '1.3'\noperations: {}\n";

   @Inject
   SubmitProposalHandler submitProposal;

   // Walking skeleton of S1_Karim déclare le contrat openapi.yaml de
   // payments/order-api comme source et Foundry affiche ses opérations
   // AC-01 — Contrat lu dans GitHub: the six operations of Order API 1.3, then a
   // generation from that contract
   @Test
   void S1_theContractReadOnMainIsShownThenGeneratedFrom() {
      given().accept(ContentType.JSON).queryParam("repository", ORDER_API).queryParam("branch", "main")
            .queryParam("path", "openapi.yaml").when().get("/api/repositories/contract").then().statusCode(200)
            .body("apiName", equalTo("Order API")).body("apiVersion", equalTo("1.3"))
            .body("operations", equalTo(List.of("GET /orders", "POST /orders", "GET /orders/{id}", "PUT /orders/{id}",
                  "DELETE /orders/{id}", "POST /orders/{id}/cancel")));

      generate().then().statusCode(201).body("files[0].path", equalTo(EXAMPLES_FILE)).body("files[0].content",
            containsString("name: Order API"));
   }

   // A file absent from the branch, a repository the App is not installed on
   @Test
   void aFileTheBranchDoesNotHoldIsNotFound() {
      given().header("Accept-Language", "fr").accept(ContentType.JSON).queryParam("repository", ORDER_API)
            .queryParam("branch", "main").queryParam("path", "absent.yaml").when().get("/api/repositories/contract")
            .then().statusCode(404).body("reason", equalTo("RepositoryContractNotFound"))
            .body("message", equalTo("aucun contrat absent.yaml sur la branche main de payments/order-api"));
      given().accept(ContentType.JSON).queryParam("repository", "payments/unknown-api").queryParam("branch", "main")
            .queryParam("path", "openapi.yaml").when().get("/api/repositories/contract").then().statusCode(404)
            .body("reason", equalTo("RepositoryContractNotFound"));
      given().accept(ContentType.JSON).queryParam("repository", "payments/../order-api").queryParam("branch", "main")
            .queryParam("path", "openapi.yaml").when().get("/api/repositories/contract").then().statusCode(400)
            .body("reason", equalTo("RepositoryLocationInvalid"));
   }

   // AC-02 — PR ouverte après validation: a dedicated branch, the reviewed title
   // and description
   @Test
   void S2_theReviewedProposalOpensItsPullRequestOnADedicatedBranch() {
      JsonPath review = generate().then().statusCode(201).extract().jsonPath();
      String proposalId = review.getString("proposalId");
      List<Map<String, String>> items = review.getList("items");
      items.forEach(item -> accept(proposalId, item.get("operation"), item.get("itemName")));
      given().accept(ContentType.JSON).contentType(ContentType.JSON).body(Map.of("title", TITLE, "body", BODY)).when()
            .put("/api/proposals/{id}/pull-request-description", proposalId).then().statusCode(200);

      openPullRequest(proposalId, ORDER_API).then().statusCode(201)
            .header("Location", "https://github.com/payments/order-api/pull/42")
            .body("address", equalTo("https://github.com/payments/order-api/pull/42"))
            .body("branch", equalTo("foundry/order-api-1.3-" + proposalId.substring(0, 8)));
      given().accept(ContentType.JSON).when().get("/api/proposals/{id}", proposalId).then().statusCode(200)
            .body("approved", equalTo(true));
   }

   // AC-03 — Pas de PR si un contrôle échoue: the failed check is named with its
   // cause, and nothing reaches GitHub
   @Test
   void S3_anInvalidExamplesFileOpensNoPullRequestAndNamesTheFailedCheck() {
      String proposalId = submit(PAYMENTS, "comment: relu par Karim\n" + EXAMPLES);
      accept(proposalId, "GET /orders", "nominal");
      long callsBefore = GitHubSimulation.settledCalls();

      openPullRequest(proposalId, ORDER_API).then().statusCode(409).body("reason", equalTo("DeliveryBlocked"))
            .body("message", containsString("APIExamples valides contre v1alpha1"))
            .body("message", containsString("propriété inconnue comment"));

      assertEquals(callsBefore, GitHubSimulation.settledCalls(), "no call reaches GitHub");
   }

   // AC-04 — Droits insuffisants signalés: the missing permission is named, and
   // only the installation is read
   @Test
   void S4_anAppWithoutContentsWriteIsRefusedBeforeAnyWrite() {
      JsonPath review = generate().then().statusCode(201).extract().jsonPath();
      String proposalId = review.getString("proposalId");
      List<Map<String, String>> items = review.getList("items");
      items.forEach(item -> accept(proposalId, item.get("operation"), item.get("itemName")));
      long callsBefore = GitHubSimulation.settledCalls();

      openPullRequest(proposalId, "payments/order-api-read-only").then().statusCode(403)
            .body("reason", equalTo("ForgePermissionMissing"))
            .body("message", equalTo("permission contents:write manquante"));

      assertEquals(callsBefore + 1, GitHubSimulation.settledCalls(),
            "only the installation is read: no token, branch, commit or pull request");
   }

   @Test
   @TestSecurity(user = "claire", roles = "claims-team")
   void anotherTeamCannotReadTheContractOfARepositoryItsSettingsDoNotAllow() {
      long callsBefore = GitHubSimulation.settledCalls();

      readContract(ORDER_API).then().statusCode(404).body("reason", equalTo("RepositoryContractNotFound"))
            .body("message", equalTo("aucun contrat openapi.yaml sur la branche main de payments/order-api"));

      assertEquals(callsBefore, GitHubSimulation.settledCalls(), "GitHub is not asked");
   }

   @Test
   @TestSecurity(user = "claire", roles = "claims-team")
   void anotherTeamCannotGenerateFromARepositoryItsSettingsDoNotAllow() {
      long callsBefore = GitHubSimulation.settledCalls();

      generate().then().statusCode(404).body("reason", equalTo("RepositoryContractNotFound"));

      assertEquals(callsBefore, GitHubSimulation.settledCalls(), "GitHub is not asked");
   }

   @Test
   @TestSecurity(user = "claire", roles = "claims-team")
   void anotherTeamCannotOpenAPullRequestIntoARepositoryItsSettingsDoNotAllow() {
      String proposalId = submit(new TeamSpaceId("claims-team"), EXAMPLES);
      accept(proposalId, "GET /orders", "nominal");
      long callsBefore = GitHubSimulation.settledCalls();

      openPullRequest(proposalId, ORDER_API).then().statusCode(404).body("reason", equalTo("ForgeRepositoryNotFound"))
            .body("message", equalTo("Foundry n'atteint pas la branche main de payments/order-api"));

      assertEquals(callsBefore, GitHubSimulation.settledCalls(), "GitHub is not asked");
      given().accept(ContentType.JSON).when().get("/api/proposals/{id}", proposalId).then().statusCode(200)
            .body("approved", equalTo(false));
   }

   // §11 Isolation: squatter-team names payments/order-api in its own
   // .foundry/config.yaml, but no administrator bound it to that repository
   // (foundry.github.team-bindings): it neither reads it nor writes to it
   @Test
   @TestSecurity(user = "sam", roles = "squatter-team")
   void aRepositoryATeamNamesInItsOwnSettingsWithoutAnAdministratorBindingIsNotReached() {
      String proposalId = submit(new TeamSpaceId("squatter-team"), EXAMPLES);
      accept(proposalId, "GET /orders", "nominal");
      long callsBefore = GitHubSimulation.settledCalls();

      readContract(ORDER_API).then().statusCode(404).body("reason", equalTo("RepositoryContractNotFound"));
      generate().then().statusCode(404).body("reason", equalTo("RepositoryContractNotFound"));
      openPullRequest(proposalId, ORDER_API).then().statusCode(404).body("reason", equalTo("ForgeRepositoryNotFound"))
            .body("message", equalTo("Foundry n'atteint pas la branche main de payments/order-api"));

      assertEquals(callsBefore, GitHubSimulation.settledCalls(), "GitHub is not asked");
      given().accept(ContentType.JSON).when().get("/api/proposals/{id}", proposalId).then().statusCode(200)
            .body("approved", equalTo(false));
   }

   @Test
   @TestSecurity(user = "quentin", roles = "qa-team")
   void aTeamSpaceThatAllowsNoRepositoryReachesNone() {
      String proposalId = submit(new TeamSpaceId("qa-team"), EXAMPLES);
      accept(proposalId, "GET /orders", "nominal");
      long callsBefore = GitHubSimulation.settledCalls();

      readContract(ORDER_API).then().statusCode(404).body("reason", equalTo("RepositoryContractNotFound"));
      readContract("claims/claims-api").then().statusCode(404).body("reason", equalTo("RepositoryContractNotFound"));
      openPullRequest(proposalId, ORDER_API).then().statusCode(404).body("reason", equalTo("ForgeRepositoryNotFound"));

      assertEquals(callsBefore, GitHubSimulation.settledCalls(), "GitHub is not asked");
   }

   private static Response readContract(String repository) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON).queryParam("repository", repository)
            .queryParam("branch", "main").queryParam("path", "openapi.yaml").when().get("/api/repositories/contract");
   }

   private static Response generate() {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON).multiPart("repository", ORDER_API)
            .multiPart("branch", "main").multiPart("path", "openapi.yaml").when().post("/api/proposals/repository");
   }

   private static Response openPullRequest(String proposalId, String repository) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("repository", repository, "base", "main")).when()
            .post("/api/proposals/{id}/pull-request", proposalId);
   }

   private static void accept(String proposalId, String operation, String itemName) {
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", operation, "itemName", itemName)).when()
            .post("/api/proposals/{id}/items/accept", proposalId).then().statusCode(200);
   }

   private String submit(TeamSpaceId teamSpace, String examples) {
      String proposalId = UUID.randomUUID().toString();
      submitProposal.handle(new SubmitProposal(proposalId, teamSpace, "Order API", "1.3", "order-api-1.3",
            List.of(new SubmittedFile(EXAMPLES_FILE, examples)),
            List.of(new ReviewItemDraft(new OperationKey("GET /orders"), "nominal", "nominal")), List.of(), List.of(),
            List.of(), Optional.of(new SubmittedFile("openapi.yaml", "openapi: 3.0.3\n"))));
      return proposalId;
   }
}
