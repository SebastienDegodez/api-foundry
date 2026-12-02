package io.github.qa.foundry.app.examples;

import static io.restassured.RestAssured.given;

import io.restassured.http.ContentType;
import io.restassured.response.Response;
import java.nio.file.Path;
import java.util.Map;

/**
 * The HTTP resources of foundry-app the story adds, as the integration tests
 * call them. DELIVER builds them:
 * <ul>
 * <li>{@code POST /api/contracts}, multipart field {@code contract}:
 * InspectContract; 200 with the contract overview, 422 with {@code reason} and
 * {@code message} when the contract is not supported;</li>
 * <li>{@code POST /api/proposals}, multipart field {@code contract}:
 * GenerateExamples then RetrieveProposal, with the optional multipart field
 * {@code technique} (story #12); 201 with the proposal review
 * ({@code proposalId}, {@code files[].path}, {@code files[].content},
 * {@code items[].operation}, {@code items[].itemName},
 * {@code items[].technique}, {@code items[].decision}, {@code pendingCount},
 * {@code approved});</li>
 * <li>{@code POST /api/proposals/{id}/items/accept}, JSON {@code operation} and
 * {@code itemName}: AcceptItem; 200 with the proposal review;</li>
 * <li>{@code POST /api/proposals/{id}/approval}: ApproveProposal; 200 with the
 * proposal review, 409 with {@code reason} and {@code message} when
 * refused;</li>
 * <li>{@code GET /api/proposals/{id}/archive}: DownloadExamplesArchive; 200
 * {@code application/zip} with a {@code Content-Disposition} attachment file
 * name, 409 with {@code reason} and {@code message} before approval.</li>
 * </ul>
 * Messages are picked from the French message file when the request says
 * {@code Accept-Language: fr}.
 */
final class FoundryApi {
   private FoundryApi() {
   }

   static Response loadContract(Path contract) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON)
            .multiPart("contract", contract.toFile(), "application/yaml").when().post("/api/contracts");
   }

   static Response generateExamples(Path contract) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON)
            .multiPart("contract", contract.toFile(), "application/yaml").when().post("/api/proposals");
   }

   static Response generateExamples(Path contract, String technique) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON)
            .multiPart("contract", contract.toFile(), "application/yaml").multiPart("technique", technique).when()
            .post("/api/proposals");
   }

   static Response acceptItem(String proposalId, String operation, String itemName) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON).contentType(ContentType.JSON)
            .body(Map.of("operation", operation, "itemName", itemName)).when()
            .post("/api/proposals/{id}/items/accept", proposalId);
   }

   static Response approve(String proposalId) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON).when()
            .post("/api/proposals/{id}/approval", proposalId);
   }

   static Response downloadArchive(String proposalId) {
      return given().header("Accept-Language", "fr").when().get("/api/proposals/{id}/archive", proposalId);
   }
}
