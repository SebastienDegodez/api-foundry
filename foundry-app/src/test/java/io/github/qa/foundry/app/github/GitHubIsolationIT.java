package io.github.qa.foundry.app.github;

import static io.restassured.RestAssured.given;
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
import io.restassured.response.Response;
import jakarta.inject.Inject;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.UUID;
import org.junit.jupiter.api.Test;

/**
 * A team space reaches only the repositories its {@code .foundry/config.yaml}
 * allows (E1.1, E1.5, §11 Isolation), deny by default. payments/order-api is
 * allowed to payments-team only: claims-team, which allows claims/claims-api,
 * can neither read a contract there, nor generate from it, nor open a pull
 * request into it; qa-team, which names no repository, reaches none. Each is
 * answered as a file or a repository Foundry does not reach, so the answer
 * never tells whether the repository exists, and nothing reaches GitHub (the
 * calls Microcks counts). Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = GitHubSimulation.class, restrictToAnnotatedClass = true)
class GitHubIsolationIT {
   private static final String ORDER_API = "payments/order-api";

   @Inject
   SubmitProposalHandler submitProposal;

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

      given().header("Accept-Language", "fr").accept(ContentType.JSON).multiPart("repository", ORDER_API)
            .multiPart("branch", "main").multiPart("path", "openapi.yaml").when().post("/api/proposals/repository")
            .then().statusCode(404).body("reason", equalTo("RepositoryContractNotFound"));

      assertEquals(callsBefore, GitHubSimulation.settledCalls(), "GitHub is not asked");
   }

   @Test
   @TestSecurity(user = "claire", roles = "claims-team")
   void anotherTeamCannotOpenAPullRequestIntoARepositoryItsSettingsDoNotAllow() {
      String proposalId = submit(new TeamSpaceId("claims-team"));
      accept(proposalId);
      long callsBefore = GitHubSimulation.settledCalls();

      openPullRequest(proposalId, ORDER_API).then().statusCode(404).body("reason", equalTo("ForgeRepositoryNotFound"))
            .body("message", equalTo("Foundry n'atteint pas la branche main de payments/order-api"));

      assertEquals(callsBefore, GitHubSimulation.settledCalls(), "GitHub is not asked");
      given().accept(ContentType.JSON).when().get("/api/proposals/{id}", proposalId).then().statusCode(200)
            .body("approved", equalTo(false));
   }

   @Test
   @TestSecurity(user = "quentin", roles = "qa-team")
   void aTeamSpaceThatAllowsNoRepositoryReachesNone() {
      String proposalId = submit(new TeamSpaceId("qa-team"));
      accept(proposalId);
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

   private static Response openPullRequest(String proposalId, String repository) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("repository", repository, "base", "main")).when()
            .post("/api/proposals/{id}/pull-request", proposalId);
   }

   private static void accept(String proposalId) {
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", "GET /orders", "itemName", "nominal")).when()
            .post("/api/proposals/{id}/items/accept", proposalId).then().statusCode(200);
   }

   private String submit(TeamSpaceId teamSpace) {
      String proposalId = UUID.randomUUID().toString();
      submitProposal.handle(new SubmitProposal(proposalId, teamSpace, "Order API", "1.3", "order-api-1.3",
            List.of(new SubmittedFile("examples/order-api-1.3.examples.yaml",
                  "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n  name: Order API\n"
                        + "  version: '1.3'\noperations: {}\n")),
            List.of(new ReviewItemDraft(new OperationKey("GET /orders"), "nominal", "nominal")), List.of(), List.of(),
            List.of(), Optional.of(new SubmittedFile("openapi.yaml", "openapi: 3.0.3\n"))));
      return proposalId;
   }
}
