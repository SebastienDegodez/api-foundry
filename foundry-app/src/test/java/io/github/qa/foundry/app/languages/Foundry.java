package io.github.qa.foundry.app.languages;

import static io.restassured.RestAssured.given;

import io.github.qa.foundry.app.examples.ReferenceDatasets;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import io.restassured.response.Response;
import java.util.List;
import java.util.Map;

/**
 * The HTTP resources of foundry-app, called by a person whose browser asks for
 * the given {@code Accept-Language}:
 * <ul>
 * <li>{@code GET /api/messages}: 200 with {@code language} and
 * {@code messages}, the web page's {@code ui.*} labels in the person's
 * language;</li>
 * <li>{@code GET /api/proposals/{id}/pull-request-description}:
 * PreparePullRequestDescription; 200 with {@code language}, {@code title} and
 * {@code body} in the team space's language, whatever the person's.</li>
 * </ul>
 */
final class Foundry {
   private final String acceptLanguage;

   private Foundry(String acceptLanguage) {
      this.acceptLanguage = acceptLanguage;
   }

   static Foundry readIn(String acceptLanguage) {
      return new Foundry(acceptLanguage);
   }

   JsonPath generatePastryExamples() {
      Response response = given()
            .header("Accept-Language", acceptLanguage).accept(ContentType.JSON).multiPart("contract",
                  ReferenceDatasets.path(ReferenceDatasets.PASTRY_CONTRACT).toFile(), "application/yaml")
            .when().post("/api/proposals");
      response.then().statusCode(201);
      return response.jsonPath();
   }

   void acceptAllBut(JsonPath review, int left) {
      List<Map<String, Object>> items = review.getList("items");
      items.subList(0, items.size() - left)
            .forEach(item -> given().header("Accept-Language", acceptLanguage).contentType(ContentType.JSON)
                  .body(Map.of("operation", item.get("operation"), "itemName", item.get("itemName"))).when()
                  .post("/api/proposals/{id}/items/accept", review.getString("proposalId")).then().statusCode(200));
   }

   Response approve(String proposalId) {
      return given().header("Accept-Language", acceptLanguage).accept(ContentType.JSON).when()
            .post("/api/proposals/{id}/approval", proposalId);
   }

   Response downloadArchive(String proposalId) {
      return given().header("Accept-Language", acceptLanguage).when().get("/api/proposals/{id}/archive", proposalId);
   }

   Response messages() {
      return given().header("Accept-Language", acceptLanguage).accept(ContentType.JSON).when().get("/api/messages");
   }

   Response pullRequestDescription(String proposalId) {
      return given().header("Accept-Language", acceptLanguage).accept(ContentType.JSON).when()
            .get("/api/proposals/{id}/pull-request-description", proposalId);
   }
}
