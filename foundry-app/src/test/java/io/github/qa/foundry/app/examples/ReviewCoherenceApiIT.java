package io.github.qa.foundry.app.examples;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * What the review of API Pastry 2.0 says, generated with the four techniques
 * and the team dictionaries of payments-team, as the page showed it: the value
 * a technique sets is traced to that technique (E1.8, E1.12), a field is
 * reported not covered only when its technique produced no example for it
 * (E1.2), each uncovered field is reported once, and a response field reuses
 * the value its request gave the field of the same name (E1.8).
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "payments-team")
class ReviewCoherenceApiIT {
   private static final String CONTRACT = "reference/api-pastry-2.0-dictionaries/api-pastry-2.0.yaml";
   private static final String PATCH = "PATCH /pastry/{name}";
   private static final String GET = "GET /pastry/{name}";

   @Test
   void theValueATechniqueSetsIsTracedToThatTechnique() {
      JsonPath review = generated();

      assertEquals(Map.of("value", "0.01", "origin", "technique boundary.values v1"),
            value(review, PATCH, "boundary.values price 0.01", "request.body.price"));
      assertEquals(Map.of("value", "\"M\"", "origin", "technique equivalence.partitions v1"),
            value(review, PATCH, "equivalence.partitions size M", "request.body.size"));
      assertEquals(Map.of("value", "\"SOLD_OUT\"", "origin", "technique equivalence.partitions v1"),
            value(review, PATCH, "equivalence.partitions status SOLD_OUT", "request.body.status"));
   }

   @Test
   void aFieldWithAnExampleOfItsTechniqueIsNotReportedUncovered() {
      List<String> uncovered = uncovered(generated());

      List.of("price boundary-values", "size equivalence-partitions", "status equivalence-partitions")
            .forEach(gap -> assertTrue(uncovered.stream().noneMatch(line -> line.startsWith(PATCH + " " + gap)),
                  gap + " reported while its examples exist: " + uncovered));
   }

   @Test
   void eachUncoveredFieldIsReportedOnce() {
      List<String> uncovered = uncovered(generated());

      assertEquals(uncovered.stream().distinct().toList(), uncovered);
   }

   @Test
   void aResponseFieldReusesTheValueItsRequestGaveTheFieldOfTheSameName() {
      JsonPath review = generated();

      assertEquals(value(review, GET, "nominal", "request.parameters.name").get("value"),
            value(review, GET, "nominal", "response.body.name").get("value"));
      assertEquals(value(review, PATCH, "nominal", "request.body.name").get("value"),
            value(review, PATCH, "nominal", "response.body.name").get("value"));
      assertEquals("0.01", value(review, PATCH, "boundary.values price 0.01", "response.body.price").get("value"));
   }

   private static JsonPath generated() {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(CONTRACT).toFile(), "application/yaml")
            .multiPart("technique", "nominal").multiPart("technique", "declared-error")
            .multiPart("technique", "boundary-values").multiPart("technique", "equivalence-partitions").when()
            .post("/api/proposals").then().statusCode(201).extract().jsonPath();
   }

   private static Map<String, Object> value(JsonPath review, String operation, String item, String path) {
      Map<String, Object> value = review.getMap("items.find { it.operation == '" + operation + "' && it.itemName == '"
            + item + "' }.values.find { it.path == '" + path + "' }");
      assertTrue(value != null, operation + " " + item + " has no value at " + path);
      return Map.of("value", value.get("value"), "origin", value.get("origin"));
   }

   private static List<String> uncovered(JsonPath review) {
      List<Map<String, Object>> gaps = review.getList("uncovered");
      return gaps.stream().map(
            gap -> gap.get("operation") + " " + gap.get("field") + " " + gap.get("technique") + " " + gap.get("reason"))
            .toList();
   }
}
