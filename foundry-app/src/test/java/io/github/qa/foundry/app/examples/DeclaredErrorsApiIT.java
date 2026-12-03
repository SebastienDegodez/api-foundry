package io.github.qa.foundry.app.examples;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNotEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import io.restassured.response.Response;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;
import tools.jackson.databind.JsonNode;
import tools.jackson.dataformat.yaml.YAMLMapper;

/**
 * The rules of story #10 that need the real adapters of foundry-infrastructure
 * (swagger-parser reader, YAML writer, message files), proven through the HTTP
 * resources of foundry-app on the reference contracts API Pastry 2.0, Order API
 * 1.3 and Payment API 2.1. Their Gherkin scenarios run at the use-case level in
 * foundry-application (declared-errors.feature).
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class DeclaredErrorsApiIT {
   private static final YAMLMapper YAML = new YAMLMapper();

   // Walking skeleton of S1_Claire obtient un exemple pour la réponse « non
   // trouvée » déclarée — AC-01
   @Test
   void S1_theNotFoundResponseOfApiPastryGetsADeclaredErrorExampleWithAValueAbsentFromTheContract() {
      JsonPath review = generated(ReferenceDatasets.PASTRY_CONTRACT);
      String file = review.getString("files[0].content");

      List<Map.Entry<String, JsonNode>> notFound = examples(file, "GET /pastry/{name}", "404");
      assertEquals(1, notFound.size(), "one example reproduces the declared 404 response");
      String name = notFound.getFirst().getValue().path("request").path("parameters").path("name").asString();
      assertFalse(name.isEmpty(), "the example names the pastry it does not find");
      assertFalse(ReferenceDatasets.text(ReferenceDatasets.PASTRY_CONTRACT).contains(name),
            "the pastry name " + name + " is absent from the contract");
      assertEquals("declared-error", technique(review, "GET /pastry/{name}", notFound.getFirst().getKey()));
      assertEquals(List.of(), ExamplesFiles.v1alpha1Errors(file));
   }

   // S2_Claire obtient un négatif par contrainte du champ obligatoire au format
   // email — AC-02
   @Test
   void S2_theRequiredEmailOfOrderApiGetsAFormatAndARequiredNegativeOnTheDeclared400() {
      JsonPath review = generated(ReferenceDatasets.ORDER_CONTRACT);
      String file = review.getString("files[0].content");

      List<Map.Entry<String, JsonNode>> invalid = examples(file, "POST /orders", "400");
      List<JsonNode> customers = invalid.stream()
            .map(example -> example.getValue().path("request").path("body").path("customer")).toList();
      assertEquals(1, customers.stream()
            .filter(customer -> "claire.martin".equals(customer.path("email").asString(null))).count(),
            "one example on the 400 response violates the email format with claire.martin");
      assertEquals(1, customers.stream().filter(customer -> customer.isObject() && !customer.has("email")).count(),
            "one example on the 400 response omits customer.email");
      ExamplesFiles.responseSchemaErrors(file, ReferenceDatasets.text(ReferenceDatasets.ORDER_CONTRACT))
            .forEach((example, errors) -> assertTrue(errors.isEmpty(), example + " " + errors));
      assertEquals(List.of(), ExamplesFiles.v1alpha1Errors(file));
   }

   // S3_Claire n'obtient aucune erreur inventée pour une opération qui n'en
   // déclare pas — AC-03
   @Test
   void S3_theDeletionOfPaymentApiGetsOnlyItsNominalExampleAndTheReportSignalsTheAbsence() {
      JsonPath review = generated(ReferenceDatasets.PAYMENT_CONTRACT);

      assertEquals(List.of("nominal"), review.getList("items.itemName"));
      assertEquals(List.of(Map.of("operation", "DELETE /payments/{paymentId}", "reason", "NoDeclaredErrorResponse",
            "message", "aucune réponse d'erreur déclarée")), review.getList("notices"));
   }

   private static JsonPath generated(String contract) {
      Response response = FoundryApi.generateExamples(ReferenceDatasets.path(contract));
      response.then().statusCode(201);
      return response.jsonPath();
   }

   /** The examples of an operation whose response has the given status. */
   private static List<Map.Entry<String, JsonNode>> examples(String file, String operation, String status) {
      List<Map.Entry<String, JsonNode>> examples = new ArrayList<>();
      YAML.readTree(file).path("operations").path(operation).properties().forEach(example -> {
         if (status.equals(example.getValue().path("response").path("status").asString())) {
            examples.add(example);
         }
      });
      assertNotEquals(0, examples.size(), operation + " has an example on " + status);
      return examples;
   }

   private static String technique(JsonPath review, String operation, String itemName) {
      List<Map<String, Object>> items = review.getList("items");
      return items.stream()
            .filter(item -> operation.equals(item.get("operation")) && itemName.equals(item.get("itemName")))
            .map(item -> (String) item.get("technique")).findFirst().orElse("no review item " + itemName);
   }
}
