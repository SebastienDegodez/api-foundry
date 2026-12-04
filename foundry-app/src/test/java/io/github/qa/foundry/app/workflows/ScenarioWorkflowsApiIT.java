package io.github.qa.foundry.app.workflows;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import io.restassured.response.Response;
import io.restassured.specification.RequestSpecification;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.net.URISyntaxException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;
import tools.jackson.databind.JsonNode;
import tools.jackson.dataformat.yaml.YAMLMapper;

/**
 * The Arazzo workflows built from Gherkin scenarios through the HTTP resource,
 * with the real adapters: the io.cucumber:gherkin reader of the reference
 * {@code order-flow.feature}, the {@code .foundry/mappings.yaml} of the
 * journeys-team space, the swagger-parser reading of the reference Order API
 * 1.3 (operationIds, named examples, links, the status enumeration), the YAML
 * writer and the Arazzo schema check of E1.10. Microcks 1.16 imports no Arazzo
 * document, so Foundry validates the structure alone. The Gherkin scenarios run
 * at the use-case level in foundry-application (scenario-workflows.feature).
 * {@code POST /api/workflows/scenarios}, multipart {@code contract},
 * {@code features} and {@code featurePaths}; {@code POST
 * /api/workflows/scenarios/file} adds {@code scenario} and {@code previewed}.
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "journeys-team")
class ScenarioWorkflowsApiIT {
   private static final String DATASET = "reference/arazzo-order-flow/";
   private static final String FEATURE = "features/order-flow.feature";
   private static final String PAY = "features/order-flow.feature#payer-une-commande";
   private static final String PAY_WORKFLOW = "workflows.workflows.find { it.scenario == '" + PAY + "' }";
   private static final YAMLMapper YAML = new YAMLMapper();

   // S1_Claire obtient un workflow de 4 étapes validé par Foundry depuis « Payer
   // une commande » — AC-01, AC-02, AC-03 (walking skeleton)
   @Test
   void S1_claireObtainsTheFourStepWorkflowOfPayerUneCommandeValidatedByFoundry() {
      JsonPath answer = build(upload()).then().statusCode(200).extract().jsonPath();

      assertEquals(Boolean.TRUE, answer.get(PAY_WORKFLOW + ".built"), answer.prettify());
      assertEquals("arazzo/payer-une-commande.arazzo.yaml", answer.getString(PAY_WORKFLOW + ".file"));
      assertEquals(YAML.readTree(text(DATASET + "payer-une-commande.arazzo.yaml")),
            YAML.readTree(answer.getString(PAY_WORKFLOW + ".document")));
      String delivery = "deliveries.find { it.scenario == '" + PAY + "' }";
      assertEquals(Boolean.TRUE, answer.get(delivery + ".checks.deliverable"), answer.prettify());
      assertEquals("passed", answer.getString(delivery + ".checks.checks.find { it.check == 'arazzo-1.1' }.outcome"));
   }

   // S4_Une étape sans opération dans Order API 1.3 est signalée et aucun
   // workflow incomplet n'est proposé — AC-04
   @Test
   void S4_theStepWithoutOperationIsFlaggedAndNoWorkflowIsProposed() {
      JsonPath answer = build(upload()).then().statusCode(200).extract().jsonPath();

      String cancel = "workflows.workflows.find { it.name == 'Annuler une commande payée' }";
      assertEquals(Boolean.FALSE, answer.get(cancel + ".built"), answer.prettify());
      assertEquals("", answer.getString(cancel + ".document"));
      assertEquals(List.of(Map.of("flag", "NoOperation", "detail", "DELETE /orders/{orderId}")),
            answer.getList(cancel + ".steps.findAll { it.flag != '' }.collect { [flag: it.flag, detail: it.detail] }"));
      assertEquals(List.of(PAY), answer.getList("deliveries.scenario"));
   }

   // S5_Le workflow ne sort qu'une fois prévisualisé, tel que Claire l'a lu —
   // AC-01
   @Test
   void S5_theWorkflowIsDownloadedOnlyAsPreviewed() {
      download("0".repeat(64)).then().statusCode(409).body("reason", equalTo("ScenarioWorkflowOutdated"));

      JsonPath answer = build(upload()).then().statusCode(200).extract().jsonPath();
      String digest = answer.getString("deliveries.find { it.scenario == '" + PAY + "' }.digest");
      String content = download(digest).then().statusCode(200)
            .header("Content-Disposition", equalTo("attachment; filename=\"payer-une-commande.arazzo.yaml\"")).extract()
            .asString();
      assertEquals(answer.getString(PAY_WORKFLOW + ".document"), content);
   }

   private static Response build(RequestSpecification request) {
      return request.accept(ContentType.JSON).when().post("/api/workflows/scenarios");
   }

   private static Response download(String previewed) {
      return upload().multiPart("scenario", PAY).multiPart("previewed", previewed).when()
            .post("/api/workflows/scenarios/file");
   }

   private static RequestSpecification upload() {
      return given().header("Accept-Language", "fr")
            .multiPart("contract", resource(DATASET + "order-api-1.3.yaml").toFile(), "application/yaml")
            .multiPart("features", FEATURE, text(DATASET + FEATURE).getBytes(StandardCharsets.UTF_8), "text/plain")
            .multiPart("featurePaths", FEATURE);
   }

   private static String text(String name) {
      try {
         return Files.readString(resource(name));
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }

   private static Path resource(String name) {
      try {
         return Path.of(ScenarioWorkflowsApiIT.class.getClassLoader().getResource(name).toURI());
      } catch (URISyntaxException e) {
         throw new IllegalStateException(name, e);
      }
   }
}
