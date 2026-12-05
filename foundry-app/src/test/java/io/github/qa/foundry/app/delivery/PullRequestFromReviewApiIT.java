package io.github.qa.foundry.app.delivery;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasItem;
import static org.hamcrest.Matchers.startsWith;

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
 * Walking skeleton of S1_Lina opens the pull request and its link is traced in
 * the journal (E1.5, E1.13): through the HTTP resource the preview calls, onto
 * GitHub simulated by Microcks ({@link PullRequestSimulation}), the pull
 * request opened is answered and the decision journal keeps it, with its
 * address and the person who opened it. Needs Docker (Testcontainers).
 */
@QuarkusTest
@QuarkusTestResource(value = PullRequestSimulation.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "lina", roles = "delivery-team")
class PullRequestFromReviewApiIT {
   static final String EXAMPLES = "apiVersion: mocks.microcks.io/v1alpha1\nkind: APIExamples\nmetadata:\n"
         + "  name: Order API\n  version: '1.3'\noperations: {}\n";
   static final String ADDRESS = "https://github.com/payments/order-api/pull/42";

   @Inject
   SubmitProposalHandler submitProposal;

   @Test
   void theOpenedPullRequestIsAnsweredAndJournaled() {
      String proposal = submitted(submitProposal);
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", "POST /orders", "itemName", "nominal")).when()
            .post("/api/proposals/{id}/items/accept", proposal).then().statusCode(200);
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("title", "foundry: examples for Order API 1.3", "body", "Exemples relus par Lina.")).when()
            .put("/api/proposals/{id}/pull-request-description", proposal).then().statusCode(200);

      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("repository", "payments/order-api", "base", "main")).when()
            .post("/api/proposals/{id}/pull-request", proposal).then().statusCode(201)
            .body("address", equalTo(ADDRESS));

      given().accept(ContentType.JSON).queryParam("proposal", proposal).when().get("/api/decisions").then()
            .statusCode(200).body("entries.findAll { it.decision == 'pull_request_opened' }.reason", hasItem(ADDRESS))
            .body("entries.findAll { it.decision == 'pull_request_opened' }.reviewer", hasItem("lina"));
   }

   // A repository another team owns is refused with its stable reason and the
   // parameters of its message, whatever the language of the text beside them
   @Test
   void aRepositoryAnotherTeamOwnsIsRefusedWithItsReasonAndParameters() {
      String proposal = submitted(submitProposal);
      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", "POST /orders", "itemName", "nominal")).when()
            .post("/api/proposals/{id}/items/accept", proposal).then().statusCode(200);

      given().header("Accept-Language", "fr").accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("repository", "payments/claims-api", "base", "main")).when()
            .post("/api/proposals/{id}/pull-request", proposal).then().statusCode(403)
            .body("reason", equalTo("RepositoryOwnedByAnotherTeam"))
            .body("parameters", equalTo(List.of("payments/claims-api", "payments-team")))
            .body("message", startsWith("Le dépôt payments/claims-api appartient à l'équipe payments-team"));
   }

   /**
    * A proposal of Order API 1.3 for delivery-team, with one example to decide:
    * the scenario the simulated GitHub answers.
    */
   static String submitted(SubmitProposalHandler submitProposal) {
      return submitted(submitProposal, EXAMPLES);
   }

   /** The same proposal, its examples file holding these examples. */
   static String submitted(SubmitProposalHandler submitProposal, String examples) {
      String proposal = UUID.randomUUID().toString();
      submitProposal.handle(new SubmitProposal(proposal, new TeamSpaceId("delivery-team"), "Order API", "1.3",
            "order-api-1.3", List.of(new SubmittedFile("examples/order-api-1.3.examples.yaml", examples)),
            List.of(new ReviewItemDraft(new OperationKey("POST /orders"), "nominal", "nominal", Optional.empty(),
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
