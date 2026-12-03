package io.github.qa.foundry.app.examples;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import io.restassured.response.Response;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;
import org.junit.jupiter.api.Test;

/**
 * The rules of story #23 that need the real adapters of foundry-infrastructure
 * (swagger-parser reader, YAML writer, ZIP writer, message files), proven
 * through the HTTP resources of foundry-app on the API Pastry 2.0 reference
 * dataset. Their Gherkin scenarios run at the use-case level in
 * foundry-application.
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class NominalExamplesApiIT {
   private static final String CONTRACT = ReferenceDatasets.PASTRY_CONTRACT;
   private static final String EXAMPLES_FILE = "examples/api-pastry-2.0.examples.yaml";

   // Walking skeleton of S1_Karim obtient un exemple nominal pour chaque
   // opération du contrat — AC-01, response schema conformance
   @Test
   void S1_eachNominalExampleConformsToTheResponseSchemaOfItsOperation() {
      JsonPath review = generated();
      String examplesFile = review.getString("files[0].content");

      assertEquals(List.of("GET /pastry", "GET /pastry/{name}", "PATCH /pastry/{name}"),
            ExamplesFiles.operationKeys(examplesFile));
      ExamplesFiles.responseSchemaErrors(examplesFile, ReferenceDatasets.text(CONTRACT))
            .forEach((example, errors) -> assertTrue(errors.isEmpty(), example + " " + errors));
   }

   // S2_Karim télécharge l'archive des exemples une fois la proposition approuvée
   // — AC-02, v1alpha1 validity
   @Test
   void S2_theApprovedArchiveHoldsAnApiExamplesFileValidAgainstV1alpha1() {
      JsonPath review = generated();
      String proposalId = review.getString("proposalId");
      FoundryApi.downloadArchive(proposalId).then().statusCode(409);
      acceptAll(review);
      FoundryApi.approve(proposalId).then().statusCode(200);

      Response download = FoundryApi.downloadArchive(proposalId);
      download.then().statusCode(200).contentType("application/zip").header("Content-Disposition",
            org.hamcrest.Matchers.containsString("api-pastry-2.0-examples.zip"));
      Map<String, String> entries = ExamplesFiles.zipEntries(download.asByteArray());
      assertEquals(List.of(EXAMPLES_FILE), List.copyOf(entries.keySet()));
      assertEquals(List.of(), ExamplesFiles.v1alpha1Errors(entries.get(EXAMPLES_FILE)));
   }

   // S3_Karim est refusé quand il approuve alors qu'un exemple attend une décision
   // — AC-03, refusal message
   @Test
   void S3_approvingWithOnePendingExampleIsRefusedWithItsReason() {
      JsonPath review = generated();
      String proposalId = review.getString("proposalId");
      FoundryApi.acceptItem(proposalId, "GET /pastry", "nominal").then().statusCode(200);
      FoundryApi.acceptItem(proposalId, "GET /pastry/{name}", "nominal").then().statusCode(200);
      // Story #10: the declared 404 of reading a pastry has its own example.
      FoundryApi.acceptItem(proposalId, "GET /pastry/{name}", "declared-error-404").then().statusCode(200);

      FoundryApi.approve(proposalId).then().statusCode(409)
            .body("reason", org.hamcrest.Matchers.equalTo("ApprovalRefused"))
            .body("message", org.hamcrest.Matchers.equalTo("1 exemple en attente"));
      FoundryApi.downloadArchive(proposalId).then().statusCode(409);
   }

   // S4_Karim est refusé quand il charge un contrat qui n'est pas REST — AC-04,
   // refusal by the real reader
   @ParameterizedTest
   @ValueSource(strings = {ReferenceDatasets.ASYNCAPI_ORDER_EVENTS, ReferenceDatasets.SWAGGER_PASTRY})
   void S4_aNonRestContractIsRefusedWithTheSupportedContractsMessage(String contract) {
      FoundryApi.loadContract(ReferenceDatasets.path(contract)).then().statusCode(422)
            .body("reason", org.hamcrest.Matchers.equalTo("ContractNotSupported")).body("message",
                  org.hamcrest.Matchers.equalTo("seuls les contrats REST (OpenAPI 3.x) sont pris en charge"));
   }

   private static JsonPath generated() {
      Response response = FoundryApi.generateExamples(ReferenceDatasets.path(CONTRACT));
      response.then().statusCode(201);
      return response.jsonPath();
   }

   private static void acceptAll(JsonPath review) {
      List<Map<String, Object>> items = review.getList("items");
      items.forEach(item -> FoundryApi
            .acceptItem(review.getString("proposalId"), (String) item.get("operation"), (String) item.get("itemName"))
            .then().statusCode(200));
   }
}
