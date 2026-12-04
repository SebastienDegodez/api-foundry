package io.github.qa.foundry.app.examples;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import io.restassured.response.Response;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;
import tools.jackson.dataformat.yaml.YAMLMapper;

/**
 * The lifecycle of a resource (E3.5) through the HTTP resources with the real
 * adapters: the reference Order API 2.0 read by swagger-parser, the examples
 * written in YAML and checked against {@code v1alpha1}, the workflow of each
 * path written in YAML and checked by {@code arazzo-1.1}, and the transitions
 * the lifecycle team declares in its
 * {@code .foundry/dictionaries/transitions.yaml} read from the file system. The
 * Gherkin scenarios run at the use-case level in foundry-application
 * (resource-lifecycle.feature).
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "lifecycle-team")
class ResourceLifecycleApiIT {
   private static final String CONTRACT = "reference/order-api-2.0-lifecycle/order-api-2.0.yaml";
   private static final String READ = "GET /orders/{orderId}";
   private static final String LIFECYCLE = "workflows.workflows.find { it.builtFrom == 'state-transitions' }";
   private static final YAMLMapper YAML = YAMLMapper.builder().build();

   // Walking skeleton of S1_Claire obtient un exemple par état de la commande,
   // chacun citant state.transitions v1
   @Test
   void S1_oneExamplePerStateOfTheOrderEachCitingTheAlgorithm() {
      JsonPath review = generated();
      String examplesFile = review.getString("files[0].content");

      assertEquals(List.of(), ExamplesFiles.v1alpha1Errors(examplesFile));
      assertEquals(List.of("PENDING", "PAID", "SHIPPED"), statuses(examplesFile));
      assertEquals(List.of("state.transitions v1"), review.getList("items.algorithm").stream().distinct().toList());
      assertEquals(List.of("state-transitions"), review.getList("items.technique").stream().distinct().toList());
   }

   // S2_Claire obtient le workflow du chemin « créer, payer, expédier »
   @Test
   void S2_theWorkflowOfThePathCreatePayShipIsBuiltAndValidated() {
      JsonPath answer = given().header("Accept-Language", "fr").accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(CONTRACT).toFile(), "application/yaml").when()
            .post("/api/workflows/scenarios").then().statusCode(200).extract().jsonPath();

      assertEquals(Boolean.TRUE, answer.get(LIFECYCLE + ".built"), answer.prettify());
      assertEquals("status-pending-paid-shipped", answer.getString(LIFECYCLE + ".workflowId"));
      assertEquals(List.of("createOrder", "payOrder", "shipOrder"), answer.getList(LIFECYCLE + ".steps.stepId"));
      assertEquals("passed", answer.getString(
            "deliveries.find { it.workflowId == 'status-pending-paid-shipped' }.checks.checks.find { it.check == 'arazzo-1.1' }.outcome"));
   }

   // S3_Claire voit 2 transitions couvertes sur 3 et la transition PENDING →
   // CANCELLED à décrire
   @Test
   void S3_theCoverageShowsTwoTransitionsOnThreeAndNamesTheMissingOne() {
      String proposal = generated().getString("proposalId");

      JsonPath coverage = given().header("Accept-Language", "fr").accept(ContentType.JSON).when()
            .get("/api/proposals/{id}/coverage", proposal).then().statusCode(200).extract().jsonPath();

      assertEquals(List.of(2, 3),
            List.of(coverage.getInt("transitions.covered"), coverage.getInt("transitions.possible")),
            coverage.prettify());
      assertEquals(List.of(Map.of("field", "status", "from", "PENDING", "to", "CANCELLED")),
            coverage.getList("transitions.missing"));
   }

   private static JsonPath generated() {
      Response response = FoundryApi.generateExamples(ReferenceDatasets.path(CONTRACT), "state-transitions");
      response.then().statusCode(201);
      return response.jsonPath();
   }

   /**
    * The status each example of the reading of an order answers, in file order.
    */
   private static List<String> statuses(String examplesFile) {
      Map<String, String> statuses = new LinkedHashMap<>();
      YAML.readTree(examplesFile).path("operations").path(READ).properties().forEach(example -> statuses
            .put(example.getKey(), example.getValue().path("response").path("body").path("status").asText()));
      return List.copyOf(statuses.values());
   }
}
