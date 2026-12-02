package io.github.qa.foundry.app.preview;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.containsString;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.not;

import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import jakarta.inject.Inject;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.UUID;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;
import org.junit.jupiter.api.Test;

/**
 * What the delivery resources refuse: another team space's proposal (404, P-I4)
 * or a team space the caller does not belong to (403, §11 Isolation), a pull
 * request text that is missing (400) or beyond GitHub's limits (422), and item
 * names that would forge Markdown links or groups in the description. The
 * review link comes from the configured address of the web page, never from the
 * request's Host header.
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "payments-team")
class DeliveryGuardsApiIT {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final TeamSpaceId QA = new TeamSpaceId("qa-team");
   private static final String EXAMPLES_FILE = "examples/api-pastry-2.0.examples.yaml";

   @Inject
   SubmitProposalHandler submitProposal;

   @ParameterizedTest
   @ValueSource(strings = {"preview", "checks", "pull-request-description"})
   void anotherTeamSpacesProposalIsNotFound(String resource) {
      String proposalId = submit(QA, List.of(draft("GET /pastry", "nominal", "compatible")));

      given().accept(ContentType.JSON).when().get("/api/proposals/{id}/{resource}", proposalId, resource).then()
            .statusCode(404).body("reason", equalTo("ProposalNotFound"));
   }

   @Test
   void anotherTeamSpacesDescriptionCannotBeEdited() {
      String proposalId = submit(QA, List.of(draft("GET /pastry", "nominal", "compatible")));

      given().accept(ContentType.JSON).contentType(ContentType.JSON).body(Map.of("title", "t", "body", "b")).when()
            .put("/api/proposals/{id}/pull-request-description", proposalId).then().statusCode(404)
            .body("reason", equalTo("ProposalNotFound"));
   }

   @ParameterizedTest
   @ValueSource(strings = {"preview", "checks", "pull-request-description"})
   void aTeamSpaceTheCallerDoesNotBelongToIsForbidden(String resource) {
      String proposalId = submit(QA, List.of(draft("GET /pastry", "nominal", "compatible")));

      given().header("Foundry-Team-Space", "qa-team").accept(ContentType.JSON).when()
            .get("/api/proposals/{id}/{resource}", proposalId, resource).then().statusCode(403)
            .body("reason", equalTo("NotATeamSpaceMember"));
   }

   @ParameterizedTest
   @ValueSource(strings = {"", "null"})
   void aMissingPullRequestTextIsABadRequest(String body) {
      String proposalId = submit(PAYMENTS, List.of(draft("GET /pastry", "nominal", "compatible")));

      given().accept(ContentType.JSON).contentType(ContentType.JSON).body(body).when()
            .put("/api/proposals/{id}/pull-request-description", proposalId).then().statusCode(400)
            .body("reason", equalTo("PullRequestTextMissing"));
   }

   @Test
   void aPullRequestTextBeyondGitHubsLimitsIsRefused() {
      String proposalId = submit(PAYMENTS, List.of(draft("GET /pastry", "nominal", "compatible")));

      edit(proposalId, "t".repeat(257), "body").statusCode(422).body("reason", equalTo("PullRequestTitleInvalid"));
      edit(proposalId, "first line\nsecond line", "body").statusCode(422).body("reason",
            equalTo("PullRequestTitleInvalid"));
      edit(proposalId, "title", "b".repeat(65_537)).statusCode(422).body("reason", equalTo("PullRequestBodyTooLong"));
      edit(proposalId, "t".repeat(256), "b".repeat(65_536)).statusCode(200);
   }

   @Test
   void itemNamesCannotForgeLinksOrGroupsAndTheReviewLinkUsesTheConfiguredAddress() {
      String proposalId = submit(PAYMENTS,
            List.of(draft("DELETE /pastry/{name}", "nominal](https://evil.example) [x", "breaking"),
                  draft("GET /pastry", "x\n## Compatible (99)", "compatible"),
                  draft("GET /pastry/{name}", "ping @octocat", "compatible")));

      given().header("Host", "attacker.example").accept(ContentType.JSON).when()
            .get("/api/proposals/{id}/pull-request-description", proposalId).then().statusCode(200)
            .body("body", not(containsString("· nominal](https://evil.example)")))
            .body("body", containsString("nominal\\](https://evil.example) \\[x"))
            .body("body", not(containsString("\n## Compatible (99)")))
            .body("body", not(containsString("attacker.example"))).body("body", containsString("ping \\@octocat"))
            .body("body", not(containsString(" @octocat")))
            .body("body", containsString("](https://foundry.test/review?proposal=" + proposalId + "#"));
   }

   private io.restassured.response.ValidatableResponse edit(String proposalId, String title, String body) {
      return given().accept(ContentType.JSON).contentType(ContentType.JSON).body(Map.of("title", title, "body", body))
            .when().put("/api/proposals/{id}/pull-request-description", proposalId).then();
   }

   private String submit(TeamSpaceId teamSpace, List<ReviewItemDraft> items) {
      String proposalId = UUID.randomUUID().toString();
      submitProposal.handle(new SubmitProposal(proposalId, teamSpace, "API Pastry", "2.0", "api-pastry-2.0",
            List.of(new SubmittedFile(EXAMPLES_FILE, "kind: APIExamples\n")), items, List.of(), List.of(), List.of()));
      return proposalId;
   }

   private static ReviewItemDraft draft(String operation, String itemName, String severity) {
      return new ReviewItemDraft(new OperationKey(operation), itemName, "nominal", Optional.empty(), List.of(),
            List.of(), Optional.empty(), Optional.of(severity));
   }
}
