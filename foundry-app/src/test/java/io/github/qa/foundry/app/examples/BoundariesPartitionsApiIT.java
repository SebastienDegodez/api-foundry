package io.github.qa.foundry.app.examples;

import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertEquals;

import tools.jackson.databind.DeserializationFeature;
import tools.jackson.databind.JsonNode;
import tools.jackson.databind.cfg.JsonNodeFeature;
import tools.jackson.dataformat.yaml.YAMLMapper;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import io.restassured.response.Response;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * The rules of story #12 that need the real adapters: the swagger-parser reader
 * reads the bounds and the enumeration of the Shop API 1.0 reference contract,
 * the YAML writer keeps exact decimals and writes a file valid against
 * {@code v1alpha1}, the review shows each item's algorithm and the coverage
 * report. Their Gherkin scenarios run at the use-case level in
 * foundry-application.
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class BoundariesPartitionsApiIT {
   private static final String OPERATION = "POST /orders";
   // Decimals read as written, so 0.00 stays 0.00.
   private static final YAMLMapper YAML = YAMLMapper.builder().enable(DeserializationFeature.USE_BIG_DECIMAL_FOR_FLOATS)
         .disable(JsonNodeFeature.STRIP_TRAILING_BIGDECIMAL_ZEROES).build();

   // Walking skeleton of S1_Claire obtient chaque borne du prix et la valeur juste
   // à l'extérieur
   @Test
   void S1_theBoundsOfThePriceAndTheValuesJustOutsideAreWrittenWithTheirStatus() {
      JsonPath review = generated("boundary-values");
      String examplesFile = review.getString("files[0].content");

      assertEquals(List.of(), ExamplesFiles.v1alpha1Errors(examplesFile));
      assertEquals(Map.of("0.01", "201", "999.99", "201", "0.00", "400", "1000.00", "400"),
            priceStatuses(examplesFile));
      assertEquals(List.of("boundary.values v1"), review.getList("items.algorithm").stream().distinct().toList());
   }

   // S2_Claire obtient un seul représentant par partition de la taille
   @Test
   void S2_theSizeGetsOneValidRepresentativeAndOneInvalidValueOnTheDeclared400() {
      JsonPath review = generated("equivalence-partitions");
      String examplesFile = review.getString("files[0].content");

      assertEquals(List.of(), ExamplesFiles.v1alpha1Errors(examplesFile));
      JsonNode examples = YAML.readTree(examplesFile).path("operations").path(OPERATION);
      assertEquals("M",
            examples.path("equivalence.partitions size M").path("request").path("body").path("size").asText());
      assertEquals("201", examples.path("equivalence.partitions size M").path("response").path("status").asText());
      assertEquals("XL",
            examples.path("equivalence.partitions size XL").path("request").path("body").path("size").asText());
      assertEquals("400", examples.path("equivalence.partitions size XL").path("response").path("status").asText());
      assertEquals(List.of("equivalence.partitions v1"),
            review.getList("items.algorithm").stream().distinct().toList());
   }

   // S3_Claire voit qu'une quantité sans bornes n'est pas couverte
   @Test
   void S3_theQuantityWithoutBoundsIsReportedAsNotCovered() {
      JsonPath review = generated("boundary-values");

      Map<String, Object> quantity = review.getMap("uncovered.find { it.field == 'quantity' }");
      assertEquals(
            Map.of("operation", OPERATION, "field", "quantity", "technique", "boundary-values", "algorithm",
                  "boundary.values v1", "reason", "no-constraint", "message", "aucune contrainte à faire varier"),
            quantity);
   }

   @Test
   void anUnknownTechniqueIsRefusedWithItsName() {
      FoundryApi.generateExamples(ReferenceDatasets.path(ReferenceDatasets.SHOP_CONTRACT), "random").then()
            .statusCode(422).body("reason", equalTo("TechniqueNotSupported"))
            .body("message", equalTo("technique inconnue : random"));
   }

   private static JsonPath generated(String technique) {
      Response response = FoundryApi.generateExamples(ReferenceDatasets.path(ReferenceDatasets.SHOP_CONTRACT),
            technique);
      response.then().statusCode(201);
      return response.jsonPath();
   }

   /** The price each boundary example sends, with the status it answers. */
   private static Map<String, String> priceStatuses(String examplesFile) {
      Map<String, String> statuses = new LinkedHashMap<>();
      YAML.readTree(examplesFile).path("operations").path(OPERATION).properties()
            .forEach(example -> statuses.put(example.getValue().path("request").path("body").path("price").asText(),
                  example.getValue().path("response").path("status").asText()));
      return statuses;
   }
}
