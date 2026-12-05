package io.github.qa.foundry.app.review;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.empty;
import static org.hamcrest.Matchers.equalTo;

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
 * No automatic merge without the team's rule, nor into a repository of two
 * teams (E4.3, FR-403, deny by default), against GitHub simulated by the shared
 * Microcks ({@link AutomaticMergeSimulation.Shared}): the administrator binds
 * payments/order-api to auto-merge-team and to payments-team. payments-team,
 * without the rule, opens its pull request and nothing is merged;
 * auto-merge-team, whose rule allows the merge, opens its pull request into
 * that shared repository and nothing is merged either: the pull request waits
 * for a person.
 */
@QuarkusTest
@QuarkusTestResource(value = AutomaticMergeSimulation.Shared.class, restrictToAnnotatedClass = true)
class AutomaticMergeDeniedApiIT {
   private static final String OPERATION = "POST /orders";
   private static final String ITEM = "nominal";
   private static final String EXAMPLES = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n"
         + "  name: Order API\n  version: '1.3'\noperations: {}\n";

   @Inject
   SubmitProposalHandler submitProposal;

   // AC — never without the rule: the pull request stays for a person
   @Test
   @TestSecurity(user = "Claire", roles = "payments-team")
   void aTeamWithoutTheRuleOpensItsPullRequestAndNothingIsMerged() {
      String proposal = submit(new TeamSpaceId("payments-team"));
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", OPERATION, "itemName", ITEM)).when()
            .post("/api/proposals/{id}/items/accept", proposal).then().statusCode(200);

      openedAndNotMerged(proposal, false);
   }

   // AC — only the team's own repository: one bound to two teams is never merged
   @Test
   @TestSecurity(user = "Karim", roles = "auto-merge-team")
   void aRepositoryBoundToAnotherTeamTooIsNeverMergedAutomatically() {
      openedAndNotMerged(submit(new TeamSpaceId("auto-merge-team")), true);
   }

   private static void openedAndNotMerged(String proposal, boolean allowed) {
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("title", "foundry: examples for Order API 1.3", "body", "Exemples relus par Karim.")).when()
            .put("/api/proposals/{id}/pull-request-description", proposal).then().statusCode(200);

      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("repository", "payments/order-api", "base", "main")).when()
            .post("/api/proposals/{id}/pull-request", proposal).then().statusCode(201);

      given().accept(ContentType.JSON).when().get("/api/proposals/{id}/automatic-merge", proposal).then()
            .statusCode(200).body("allowed", equalTo(allowed)).body("state", equalTo("none"));
      given().accept(ContentType.JSON).when().get("/api/decisions?proposal={id}", proposal).then().statusCode(200)
            .body("entries.findAll { it.decision == 'automatically_merged' }", empty());
   }

   private String submit(TeamSpaceId teamSpace) {
      String proposal = UUID.randomUUID().toString();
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
