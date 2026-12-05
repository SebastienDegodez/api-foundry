package io.github.qa.foundry.app.azuredevops;

import static org.junit.jupiter.api.Assertions.assertTrue;
import java.net.URL;
import io.quarkus.test.common.http.TestHTTPResource;
import io.github.qa.foundry.app.shared.FoundryCliRun;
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
 * Reading a contract and opening a pull request in Azure DevOps (E1.1, E1.5)
 * through the HTTP resources with {@code forge=azure-devops}, the use cases,
 * the routing by forge and the Azure DevOps adapter, against Azure DevOps
 * simulated by Microcks in a container ({@link AzureDevOpsSimulation}, PRD §11
 * Tests). The simulation checks every request; the calls Microcks counts prove
 * what Foundry did not send. A team space reaches only the Azure DevOps
 * repositories its {@code .foundry/config.yaml} names and an administrator
 * bound to it (§11 Isolation). Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = AzureDevOpsSimulation.class, restrictToAnnotatedClass = true)
class AzureDevOpsRepositoriesApiIT {
   @TestHTTPResource("/")
   URL index;

   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final String FORGE = "azure-devops";
   private static final String ORDER_API = "contoso/Payments/order-api";
   private static final String EXAMPLES_FILE = "examples/order-api-1.3.examples.yaml";
   private static final String TITLE = "foundry: examples for Order API 1.3";
   private static final String BODY = "Exemples relus par Karim.";

   @Inject
   SubmitProposalHandler submitProposal;

   // Walking skeleton of S1_Karim déclare le contrat openapi.yaml du dépôt Azure
   // DevOps order-api comme source et Foundry affiche ses opérations
   // AC-01 — Contrat lu dans Azure DevOps: the six operations of Order API 1.3,
   // then a generation from that contract
   @Test
   @TestSecurity(user = "karim", roles = "payments-team")
   void S1_theContractReadOnMainIsShownThenGeneratedFrom() {
      readContract(ORDER_API, "openapi.yaml").then().statusCode(200).body("apiName", equalTo("Order API"))
            .body("apiVersion", equalTo("1.3")).body("operations", equalTo(List.of("GET /orders", "POST /orders",
                  "GET /orders/{id}", "PUT /orders/{id}", "DELETE /orders/{id}", "POST /orders/{id}/cancel")));

      generate().then().statusCode(201).body("files[0].path", equalTo(EXAMPLES_FILE)).body("files[0].content",
            containsString("name: Order API"));
   }

   @Test
   @TestSecurity(user = "karim", roles = "payments-team")
   void aFileTheBranchDoesNotHoldIsNotFound() {
      readContract(ORDER_API, "absent.yaml").then().statusCode(404)
            .body("reason", equalTo("RepositoryContractNotFound"))
            .body("message", equalTo("aucun contrat absent.yaml sur la branche main de contoso/Payments/order-api"));
      readContract("contoso/Payments/unknown-api", "openapi.yaml").then().statusCode(404).body("reason",
            equalTo("RepositoryContractNotFound"));
      readContract("Payments/order-api", "openapi.yaml").then().statusCode(400).body("reason",
            equalTo("RepositoryLocationInvalid"));
   }

   // The first launch counts the contract files of a declared Azure DevOps
   // repository on main, as it does on GitHub (E5.6)
   @Test
   @TestSecurity(user = "karim", roles = "payments-team")
   void theFirstLaunchCountsTheContractFilesOfAnAzureDevOpsRepository() {
      given().accept(ContentType.JSON).queryParam("forge", FORGE).queryParam("repository", ORDER_API)
            .queryParam("files", "**/openapi.{yaml,json}").when().get("/api/team-space/setup/contracts").then()
            .statusCode(200).body("count", equalTo(2))
            .body("paths", equalTo(List.of("openapi.yaml", "claims/openapi.json"))).body("truncated", equalTo(false));
   }

   // AC-02 — PR ouverte après validation: a dedicated branch, the reviewed title
   // and description
   @Test
   @TestSecurity(user = "karim", roles = "payments-team")
   void S2_theReviewedProposalOpensItsPullRequestOnADedicatedBranch() {
      JsonPath review = generate().then().statusCode(201).extract().jsonPath();
      String proposalId = review.getString("proposalId");
      List<Map<String, String>> items = review.getList("items");
      items.forEach(item -> accept(proposalId, item.get("operation"), item.get("itemName")));
      given().accept(ContentType.JSON).contentType(ContentType.JSON).body(Map.of("title", TITLE, "body", BODY)).when()
            .put("/api/proposals/{id}/pull-request-description", proposalId).then().statusCode(200);

      openPullRequest(proposalId, ORDER_API).then().statusCode(201)
            .header("Location", "https://dev.azure.com/contoso/Payments/_git/order-api/pullrequest/42")
            .body("address", equalTo("https://dev.azure.com/contoso/Payments/_git/order-api/pullrequest/42"))
            .body("branch", equalTo("foundry/order-api-1.3-" + proposalId.substring(0, 8)));
      given().accept(ContentType.JSON).when().get("/api/proposals/{id}", proposalId).then().statusCode(200)
            .body("approved", equalTo(true));
   }

   // AC-03 — Pas de PR si un contrôle échoue: the failed check is named with its
   // cause, and nothing reaches Azure DevOps
   @Test
   @TestSecurity(user = "karim", roles = "payments-team")
   void S3_anInvalidExamplesFileOpensNoPullRequestAndNamesTheFailedCheck() {
      String proposalId = submit(PAYMENTS, "comment: relu par Karim\napiVersion: mocks.microcks.io/v1alpha1\n"
            + "kind: APIExamples\nmetadata:\n  name: Order API\n  version: '1.3'\noperations: {}\n");
      accept(proposalId, "GET /orders", "nominal");
      long callsBefore = AzureDevOpsSimulation.settledCalls();

      openPullRequest(proposalId, ORDER_API).then().statusCode(409).body("reason", equalTo("DeliveryBlocked"))
            .body("message", containsString("APIExamples valides"))
            .body("message", containsString("propriété inconnue comment"));

      assertEquals(callsBefore, AzureDevOpsSimulation.settledCalls(), "no call reaches Azure DevOps");
   }

   // AC-04 — Droits insuffisants signalés: the missing right is named, and only
   // the repository and its rights are read
   @Test
   @TestSecurity(user = "karim", roles = "payments-team")
   void S4_aTokenWithoutCodeWriteIsRefusedBeforeAnyWrite() {
      JsonPath review = generate().then().statusCode(201).extract().jsonPath();
      String proposalId = review.getString("proposalId");
      List<Map<String, String>> items = review.getList("items");
      items.forEach(item -> accept(proposalId, item.get("operation"), item.get("itemName")));
      long callsBefore = AzureDevOpsSimulation.settledCalls();

      openPullRequest(proposalId, "contoso/Payments/order-api-read-only").then().statusCode(403)
            .body("reason", equalTo("ForgePermissionMissing"))
            .body("message", equalTo("permission Code (Read & Write) manquante"));

      assertEquals(callsBefore + 2, AzureDevOpsSimulation.settledCalls(),
            "only the repository and its rights are read: no push, no pull request");
   }

   // §11 Isolation: claims-team allows no Azure DevOps repository
   @Test
   @TestSecurity(user = "claire", roles = "claims-team")
   void anotherTeamReachesNoAzureDevOpsRepositoryItsSettingsDoNotAllow() {
      String proposalId = submitValid(new TeamSpaceId("claims-team"));
      accept(proposalId, "GET /orders", "nominal");
      long callsBefore = AzureDevOpsSimulation.settledCalls();

      readContract(ORDER_API, "openapi.yaml").then().statusCode(404).body("reason",
            equalTo("RepositoryContractNotFound"));
      openPullRequest(proposalId, ORDER_API).then().statusCode(404).body("reason", equalTo("ForgeRepositoryNotFound"))
            .body("message", equalTo("Foundry n'atteint pas la branche main de contoso/Payments/order-api"));

      assertEquals(callsBefore, AzureDevOpsSimulation.settledCalls(), "Azure DevOps is not asked");
      given().accept(ContentType.JSON).when().get("/api/proposals/{id}", proposalId).then().statusCode(200)
            .body("approved", equalTo(false));
   }

   // §11 Isolation: squatter-team names contoso/Payments/order-api in its own
   // .foundry/config.yaml, but no administrator bound it to that repository
   // (foundry.azure-devops.team-bindings): it neither reads it nor writes to it
   @Test
   @TestSecurity(user = "sam", roles = "squatter-team")
   void aRepositoryATeamNamesInItsOwnSettingsWithoutAnAdministratorBindingIsNotReached() {
      String proposalId = submitValid(new TeamSpaceId("squatter-team"));
      accept(proposalId, "GET /orders", "nominal");
      long callsBefore = AzureDevOpsSimulation.settledCalls();

      readContract(ORDER_API, "openapi.yaml").then().statusCode(404).body("reason",
            equalTo("RepositoryContractNotFound"));
      openPullRequest(proposalId, ORDER_API).then().statusCode(404).body("reason", equalTo("ForgeRepositoryNotFound"))
            .body("message", equalTo("Foundry n'atteint pas la branche main de contoso/Payments/order-api"));

      assertEquals(callsBefore, AzureDevOpsSimulation.settledCalls(), "Azure DevOps is not asked");
   }

   // Each forge is reached by its own gateway: GitHub, without its App, is
   // unavailable while Azure DevOps answers
   @Test
   @TestSecurity(user = "karim", roles = "payments-team")
   void aRepositoryIsReadByTheGatewayOfItsForge() {
      given().header("Accept-Language", "fr").accept(ContentType.JSON).queryParam("repository", "payments/order-api")
            .queryParam("branch", "main").queryParam("path", "openapi.yaml").when().get("/api/repositories/contract")
            .then().statusCode(503).body("message", equalTo("GitHub indisponible"));
      readContract(ORDER_API, "openapi.yaml").then().statusCode(200);
   }

   private static Response readContract(String repository, String path) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON).queryParam("forge", FORGE)
            .queryParam("repository", repository).queryParam("branch", "main").queryParam("path", path).when()
            .get("/api/repositories/contract");
   }

   private static Response generate() {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON).multiPart("forge", FORGE)
            .multiPart("repository", ORDER_API).multiPart("branch", "main").multiPart("path", "openapi.yaml").when()
            .post("/api/proposals/repository");
   }

   private static Response openPullRequest(String proposalId, String repository) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("forge", FORGE, "repository", repository, "base", "main")).when()
            .post("/api/proposals/{id}/pull-request", proposalId);
   }

   private static void accept(String proposalId, String operation, String itemName) {
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", operation, "itemName", itemName)).when()
            .post("/api/proposals/{id}/items/accept", proposalId).then().statusCode(200);
   }

   private String submitValid(TeamSpaceId teamSpace) {
      return submit(teamSpace, "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n"
            + "  name: Order API\n  version: '1.3'\noperations: {}\n");
   }

   private String submit(TeamSpaceId teamSpace, String examples) {
      String proposalId = UUID.randomUUID().toString();
      submitProposal.handle(new SubmitProposal(proposalId, teamSpace, "Order API", "1.3", "order-api-1.3",
            List.of(new SubmittedFile(EXAMPLES_FILE, examples)),
            List.of(new ReviewItemDraft(new OperationKey("GET /orders"), "nominal", "nominal")), List.of(), List.of(),
            List.of(), Optional.of(new SubmittedFile("openapi.yaml", "openapi: 3.0.3\n"))));
      return proposalId;
   }

   // E5.4: the CLI opens the same pull request, and a delivery the checks
   // block ends with 2, so the pipeline stops on it
   @Test
   @TestSecurity(user = "karim", roles = "payments-team")
   void theCliOpensThePullRequestAndEndsWithTwoWhenACheckBlocksIt() {
      JsonPath review = generate().then().statusCode(201).extract().jsonPath();
      String proposalId = review.getString("proposalId");
      List<Map<String, String>> items = review.getList("items");
      items.forEach(item -> accept(proposalId, item.get("operation"), item.get("itemName")));
      given().accept(ContentType.JSON).contentType(ContentType.JSON).body(Map.of("title", TITLE, "body", BODY)).when()
            .put("/api/proposals/{id}/pull-request-description", proposalId).then().statusCode(200);
      String invalid = submit(PAYMENTS, "comment: relu par Karim\napiVersion: mocks.microcks.io/v1alpha1\n"
            + "kind: APIExamples\nmetadata:\n  name: Order API\n  version: '1.3'\noperations: {}\n");
      accept(invalid, "GET /orders", "nominal");

      FoundryCliRun opened = FoundryCliRun.of(index, "pr", "--proposal", proposalId, "--forge", FORGE, "--repository",
            ORDER_API);
      FoundryCliRun blocked = FoundryCliRun.of(index, "pr", "--proposal", invalid, "--forge", FORGE, "--repository",
            ORDER_API, "--lang", "fr");

      assertEquals(0, opened.exitCode(), opened.errors());
      assertEquals("Pull request opened: https://dev.azure.com/contoso/Payments/_git/order-api/pullrequest/42 (branch "
            + "foundry/order-api-1.3-" + proposalId.substring(0, 8) + ")\n", opened.output());
      assertEquals(2, blocked.exitCode(), blocked.errors());
      assertTrue(blocked.errors().contains("APIExamples valides"), blocked.errors());
   }

}
