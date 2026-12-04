package io.github.qa.foundry.app.preview;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.hamcrest.Matchers.containsString;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.everyItem;
import static org.hamcrest.Matchers.not;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.github.qa.foundry.application.proposal.api.ReviewItemDraft;
import io.github.qa.foundry.application.proposal.api.SubmitProposal;
import io.github.qa.foundry.application.proposal.api.SubmitProposalHandler;
import io.github.qa.foundry.application.proposal.api.SubmittedFile;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import jakarta.inject.Inject;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.UUID;
import org.junit.jupiter.api.Test;

/**
 * AC-02 and AC-03 of story #21 (FR-110, FR-120) through the HTTP resources and
 * the real gateway DeliveryChecks: an APIExamples file with an unknown root
 * property blocks the approval, named in the person's language; a generated
 * proposal passes every check; the pull request description groups its changes
 * by severity, links its breaking change to the review and keeps the text a
 * person wrote. A proposal whose file a generator cannot write is submitted
 * through the open host service, as a producer would.
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "payments-team")
class DeliveryChecksApiIT {
   private static final TeamSpaceId PAYMENTS = new TeamSpaceId("payments-team");
   private static final String EXAMPLES_FILE = "examples/api-pastry-2.0.examples.yaml";

   @Inject
   SubmitProposalHandler submitProposal;

   // S2_Claire est bloquée quand un fichier APIExamples contient une propriété
   // inconnue — end to end, with the v1alpha1 schema of Microcks
   @Test
   void S2_anUnknownRootPropertyBlocksTheDeliveryAndIsNamed() {
      String proposalId = submit("comment: relu par Claire\n" + pastryExamples(),
            List.of(new ReviewItemDraft(new OperationKey("GET /pastry"), "nominal", "nominal")));
      accept(proposalId, "GET /pastry", "nominal");

      given().header("Accept-Language", "fr").accept(ContentType.JSON).when()
            .post("/api/proposals/{id}/approval", proposalId).then().statusCode(409)
            .body("reason", equalTo("DeliveryBlocked"))
            .body("message", containsString("APIExamples valides contre v1alpha1"))
            .body("message", containsString("propriété inconnue comment"));

      JsonPath checks = given().header("Accept-Language", "fr").accept(ContentType.JSON).when()
            .get("/api/proposals/{id}/checks", proposalId).then().statusCode(200).extract().jsonPath();
      assertFalse(checks.getBoolean("deliverable"));
      assertEquals(
            List.of(Map.of("reason", "UnknownProperty", "path", EXAMPLES_FILE, "detail", "comment", "message",
                  EXAMPLES_FILE + " : propriété inconnue comment", "fails", true)),
            checks.getList("checks.find { it.check == 'api-examples-v1alpha1' }.findings"));
      given().when().get("/api/proposals/{id}/archive", proposalId).then().statusCode(409).body("reason",
            equalTo("ArchiveUnavailable"));
   }

   // A generated proposal passes every check and is approved
   @Test
   void aGeneratedProposalPassesEveryCheck() {
      String proposalId = given()
            .accept(ContentType.JSON).multiPart("contract",
                  ReferenceDatasets.path(ReferenceDatasets.PASTRY_CONTRACT).toFile(), "application/yaml")
            .when().post("/api/proposals").then().statusCode(201).extract().path("proposalId");

      given().header("Accept-Language", "en").accept(ContentType.JSON).when()
            .get("/api/proposals/{id}/checks", proposalId).then().statusCode(200).body("deliverable", equalTo(true))
            .body("checks.check",
                  equalTo(List.of("openapi-valid", "api-examples-v1alpha1", "operation-keys", "arazzo-1.1", "no-secret",
                        "ai-file-flagged")))
            .body("checks.outcome", everyItem(equalTo("passed")))
            .body("checks.name", equalTo(List.of("OpenAPI valid", "APIExamples valid against v1alpha1",
                  "Operation keys match the contract", "Arazzo workflows valid", "No secret", "AI file flagged")));
   }

   // A login API shows a password in its examples: flagged for a look, never
   // blocking (E1.10)
   @Test
   void aPasswordInALoginExampleIsFlaggedAndTheDeliveryGoesThrough() {
      String proposalId = submit("# login body: {\"login\":\"claire\",\"password\":\"P@ssw0rd!\"}\n" + pastryExamples(),
            List.of(new ReviewItemDraft(new OperationKey("GET /pastry"), "nominal", "nominal")));
      accept(proposalId, "GET /pastry", "nominal");

      given().header("Accept-Language", "en").accept(ContentType.JSON).when()
            .get("/api/proposals/{id}/checks", proposalId).then().statusCode(200).body("deliverable", equalTo(true))
            .body("checks.find { it.check == 'no-secret' }.outcome", equalTo("flagged"))
            .body("checks.find { it.check == 'no-secret' }.findings[0].reason", equalTo("SecretSuspected"));
      given().accept(ContentType.JSON).when().post("/api/proposals/{id}/approval", proposalId).then().statusCode(200);
   }

   // A blocked approval names what blocks it, never what is only flagged for a
   // look in the same check (E1.10)
   @Test
   void aBlockedApprovalNamesOnlyTheFindingsThatBlock() {
      String proposalId = submit(
            "# key: AKIAIOSFODNN7EXAMPLE\n# login body: {\"login\":\"claire\",\"password\":\"P@ssw0rd!\"}\n"
                  + pastryExamples(),
            List.of(new ReviewItemDraft(new OperationKey("GET /pastry"), "nominal", "nominal")));
      accept(proposalId, "GET /pastry", "nominal");

      given().header("Accept-Language", "en").accept(ContentType.JSON).when()
            .get("/api/proposals/{id}/checks", proposalId).then().statusCode(200)
            .body("checks.find { it.check == 'no-secret' }.findings.reason",
                  equalTo(List.of("SecretFound", "SecretSuspected")))
            .body("checks.find { it.check == 'no-secret' }.findings.fails", equalTo(List.of(true, false)));
      given().header("Accept-Language", "en").accept(ContentType.JSON).when()
            .post("/api/proposals/{id}/approval", proposalId).then().statusCode(409)
            .body("reason", equalTo("DeliveryBlocked")).body("message", containsString("secret found"))
            .body("message", not(containsString("looks like a credential")));
   }

   // S3_Claire lit une description de PR groupée par gravité et la modifie — end
   // to end: headings of payments-team's language, link of the breaking change
   @Test
   void S3_theDescriptionIsGroupedBySeverityLinksTheBreakingChangeAndKeepsTheEditedText() {
      String proposalId = submit(pastryExamples(),
            List.of(draft("DELETE /pastry/{name}", "breaking"), draft("GET /pastry", "compatible"),
                  draft("GET /pastry/{name}", "compatible"), draft("PATCH /pastry/{name}", "compatible")));

      given().header("Accept-Language", "en").accept(ContentType.JSON).when()
            .get("/api/proposals/{id}/pull-request-description", proposalId).then().statusCode(200)
            .body("language", equalTo("fr")).body("edited", equalTo(false))
            .body("body", containsString("## Cassant (1)")).body("body", containsString("## Compatible (3)"))
            .body("body",
                  containsString("- [DELETE /pastry/{name} · nominal](https://foundry.test/review?proposal="
                        + proposalId + "#DELETE%20%2Fpastry%2F%7Bname%7D%20nominal)"))
            .body("body", containsString("- GET /pastry · nominal\n"))
            .body("body", not(containsString("[GET /pastry · nominal]")));

      given().accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("title", "foundry: exemples API Pastry 2.0", "body", "Relu par Claire.")).when()
            .put("/api/proposals/{id}/pull-request-description", proposalId).then().statusCode(200)
            .body("title", equalTo("foundry: exemples API Pastry 2.0")).body("body", equalTo("Relu par Claire."))
            .body("edited", equalTo(true));
      given().accept(ContentType.JSON).when().get("/api/proposals/{id}/pull-request-description", proposalId).then()
            .statusCode(200).body("title", equalTo("foundry: exemples API Pastry 2.0"));
   }

   private String submit(String examples, List<ReviewItemDraft> items) {
      String proposalId = UUID.randomUUID().toString();
      submitProposal.handle(new SubmitProposal(proposalId, PAYMENTS, "API Pastry", "2.0", "api-pastry-2.0",
            List.of(new SubmittedFile(EXAMPLES_FILE, examples)), items, List.of(), List.of(), List.of(),
            Optional.of(new SubmittedFile("api-pastry-2.0.yaml",
                  read(ReferenceDatasets.path(ReferenceDatasets.PASTRY_CONTRACT))))));
      return proposalId;
   }

   private static ReviewItemDraft draft(String operation, String severity) {
      return new ReviewItemDraft(new OperationKey(operation), "nominal", "nominal", Optional.empty(), List.of(),
            List.of(), Optional.empty(), Optional.of(severity));
   }

   private static void accept(String proposalId, String operation, String itemName) {
      given().contentType(ContentType.JSON).body(Map.of("operation", operation, "itemName", itemName)).when()
            .post("/api/proposals/{id}/items/accept", proposalId).then().statusCode(200);
   }

   private static String pastryExamples() {
      return read(ReferenceDatasets.path("reference/api-pastry-2.0/expected/examples/api-pastry-2.0.examples.yaml"));
   }

   private static String read(java.nio.file.Path path) {
      try {
         return Files.readString(path, StandardCharsets.UTF_8);
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
