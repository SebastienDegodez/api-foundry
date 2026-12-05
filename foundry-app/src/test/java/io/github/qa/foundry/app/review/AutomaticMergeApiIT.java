package io.github.qa.foundry.app.review;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.empty;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.everyItem;
import static org.hamcrest.Matchers.hasSize;
import static org.hamcrest.Matchers.notNullValue;
import static org.hamcrest.Matchers.nullValue;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.application.proposal.api.ValueDraft;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.response.ValidatableResponse;
import jakarta.inject.Inject;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.UUID;
import org.junit.jupiter.api.Test;

/**
 * Automatic merge through HTTP (E4.3, FR-403, §11 Audit), against GitHub
 * simulated by the shared Microcks ({@link AutomaticMergeSimulation}):
 * {@code auto-merge-team} writes {@code autoAccept: true} and
 * {@code autoMerge: true}, and the administrator binds payments/order-api to
 * it. Its proposal whose every item the team rule accepted opens its pull
 * request, and Foundry merges it with the commit it pushed: the simulation
 * accepts only that commit, so its merge commit proves what Foundry sent; a
 * pull request whose head is another commit is stopped, never merged. Journaled
 * in the team rule's name; a cancellation afterwards proposes a withdrawal,
 * never a revert. A team without the rule, or a repository of two teams:
 * {@link AutomaticMergeDeniedApiIT}.
 */
@QuarkusTest
@QuarkusTestResource(value = AutomaticMergeSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "Karim", roles = "auto-merge-team")
class AutomaticMergeApiIT {
   private static final String ORDER_API = "payments/order-api";
   private static final String OPERATION = "POST /orders";
   private static final String ITEM = "nominal";
   private static final String PULL_REQUEST = "https://github.com/payments/order-api/pull/42";
   private static final String EXAMPLES = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n"
         + "  name: Order API\n  version: '1.3'\noperations: {}\n";

   @Inject
   SubmitProposalHandler submitProposal;

   // AC — the pull request Foundry opened is merged by the team rule
   @Test
   void aProposalTheTeamRuleAcceptedIsMergedOnTheForgeWithTheHeadFoundryRead() {
      String proposal = submit(new TeamSpaceId("auto-merge-team"));
      describe(proposal);

      open(proposal).statusCode(201).body("address", equalTo(PULL_REQUEST));

      merge(proposal).body("allowed", equalTo(true)).body("state", equalTo("merged"))
            .body("address", equalTo(PULL_REQUEST)).body("detail", equalTo("9f8e7d6c5b4a39281706f5e4d3c2b1a098765432"))
            .body("cause", nullValue());
      given().accept(ContentType.JSON).when().get("/api/decisions?proposal={id}", proposal).then().statusCode(200)
            .body("entries.findAll { it.decision == 'automatically_merged' }", hasSize(1))
            .body("entries.findAll { it.decision == 'automatically_merged' }.reviewer", everyItem(equalTo("team rule")))
            .body("entries.find { it.decision == 'automatically_merged' }.reason",
                  equalTo(PULL_REQUEST + " · 9f8e7d6c5b4a39281706f5e4d3c2b1a098765432"));
   }

   // AC — a commit pushed on the branch after Foundry's is never merged
   @Test
   void aPullRequestWhoseHeadIsNoLongerTheCommitFoundryPushedIsStoppedNotMerged() {
      String proposal = submit(new TeamSpaceId("auto-merge-team"), "pushed01-" + UUID.randomUUID());
      describe(proposal);

      open(proposal).statusCode(201).body("address", equalTo("https://github.com/payments/order-api/pull/55"));

      merge(proposal).body("state", equalTo("stopped")).body("cause", equalTo("head-changed")).body("detail",
            equalTo("#55 · c3d4e5f6a7b8c9d0e1f2a3b4c5d6e7f8a9b0c1d2"));
      given().accept(ContentType.JSON).when().get("/api/decisions?proposal={id}", proposal).then().statusCode(200)
            .body("entries.findAll { it.decision == 'automatically_merged' }", empty())
            .body("entries.find { it.decision == 'automatic_merge_stopped' }.reason",
                  equalTo("head-changed · #55 · c3d4e5f6a7b8c9d0e1f2a3b4c5d6e7f8a9b0c1d2"));
   }

   // AC — after the merge, a cancellation proposes a withdrawal: no revert
   @Test
   void aCancellationAfterTheMergeProposesAWithdrawal() {
      String proposal = submit(new TeamSpaceId("auto-merge-team"));
      describe(proposal);
      open(proposal).statusCode(201);

      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", OPERATION, "itemName", ITEM)).when()
            .post("/api/proposals/{id}/items/cancel-acceptance", proposal).then().statusCode(200)
            .body("withdrawalProposalId", notNullValue());
      merge(proposal).body("state", equalTo("merged"));
   }

   private static void describe(String proposal) {
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("title", "foundry: examples for Order API 1.3", "body", "Exemples relus par Karim.")).when()
            .put("/api/proposals/{id}/pull-request-description", proposal).then().statusCode(200);
   }

   private static ValidatableResponse open(String proposal) {
      return given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("repository", ORDER_API, "base", "main")).when()
            .post("/api/proposals/{id}/pull-request", proposal).then();
   }

   private static ValidatableResponse merge(String proposal) {
      return given().accept(ContentType.JSON).when().get("/api/proposals/{id}/automatic-merge", proposal).then()
            .statusCode(200);
   }

   private String submit(TeamSpaceId teamSpace) {
      return submit(teamSpace, UUID.randomUUID().toString());
   }

   private String submit(TeamSpaceId teamSpace, String proposal) {
      submitProposal.handle(new SubmitProposal(proposal, teamSpace, "Order API", "1.3", "order-api-1.3",
            List.of(new SubmittedFile("examples/order-api-1.3.examples.yaml", EXAMPLES)),
            List.of(new ReviewItemDraft(new OperationKey(OPERATION), ITEM, "nominal", Optional.empty(),
                  List.of(new ValueDraft("request.body.reference", "\"ORD-104233\"", "contract")), List.of())),
            List.of(), List.of(), List.of(), Optional.of(new SubmittedFile("openapi.yaml", contract()))));
      return proposal;
   }

   private static String contract() {
      try {
         return Files.readString(ReferenceDatasets.path("reference/order-api-1.3/order-api-1.3.yaml"));
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      }
   }
}
