package io.github.qa.foundry.app.traffic;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.contains;
import static org.hamcrest.Matchers.containsString;
import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.quarkus.test.common.QuarkusTestResource;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import io.swagger.v3.oas.models.OpenAPI;
import io.swagger.v3.oas.models.media.Schema;
import io.swagger.v3.parser.OpenAPIV3Parser;
import io.swagger.v3.parser.core.models.ParseOptions;
import io.swagger.v3.parser.core.models.SwaggerParseResult;
import jakarta.inject.Inject;
import java.util.List;
import java.util.Map;
import java.util.Set;
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.MethodOrderer;
import org.junit.jupiter.api.Order;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.TestInstance;
import org.junit.jupiter.api.TestMethodOrder;

/**
 * An OpenAPI consolidated from the traffic of a flow without contract (E2.4;
 * FR-204), through the HTTP resources: the OTLP receiver reads a real protobuf
 * export of orders-svc ({@link ContractFromTrafficSources}), Karim confirms its
 * path patterns, previews the document (the checks of E1.10 run on it with
 * swagger-parser) and downloads it with the digest he previewed. The document
 * is read back with swagger-parser, as a consumer would. The Gherkin scenarios
 * run at the use-case level in foundry-application
 * (contract-from-traffic.feature).
 */
@QuarkusTest
@QuarkusTestResource(value = ContractFromTrafficSources.class, restrictToAnnotatedClass = true)
@TestSecurity(user = "karim", roles = "orders-team")
@TestInstance(TestInstance.Lifecycle.PER_CLASS)
@TestMethodOrder(MethodOrderer.OrderAnnotation.class)
class ContractFromTrafficApiIT {
   private static final String FLOW = ContractFromTrafficSources.FLOW;

   @Inject
   OtlpReceiver receiver;

   @BeforeAll
   void theCollectorExportedOrdersSvc() {
      ContractFromTrafficSources.exported(receiver.port());
   }

   // AC-03 — no delivery before the preview; a pattern still proposed stays out
   @Test
   @Order(1)
   void AC03_nothingIsDeliveredBeforeAPatternIsConfirmedAndTheDocumentPreviewed() {
      JsonPath preview = given().queryParam("flow", FLOW).get("/api/traffic/contracts").then().statusCode(200)
            .body("contract.operations", equalTo(List.of()))
            .body("contract.toConfirm.collect { it.method + ' ' + it.pattern + ' ' + it.calls }",
                  contains("POST /orders 43", "GET /orders/{orderId} 2", "GET /orders/history 1"))
            .extract().jsonPath();
      given().queryParam("flow", FLOW).queryParam("previewed", preview.getString("digest"))
            .get("/api/traffic/contracts/file").then().statusCode(409).body("reason", equalTo("TrafficContractEmpty"));
   }

   // AC-01, AC-02, AC-03 — required and optional fields with their counts, the
   // type conflict flagged and not decided, the confirmed patterns as written
   @Test
   @Order(2)
   void AC01_AC02_AC03_karimPreviewsTheConsolidatedOpenApiOfOrdersSvc() {
      List.of("/orders", "/orders/{orderId}", "/orders/history")
            .forEach(pattern -> given().contentType("application/json").body(Map.of("pattern", pattern))
                  .post("/api/traffic/path-patterns/confirmation").then().statusCode(200));

      JsonPath preview = given().queryParam("flow", FLOW).get("/api/traffic/contracts").then().statusCode(200)
            .body("file", equalTo("orders-svc.openapi.yaml"))
            .body("contract.algorithms", contains("schema.inference v1", "path.naming v1"))
            .body("contract.operations.collect { it.method + ' ' + it.path + ' ' + it.calls }",
                  contains("POST /orders 43", "GET /orders/{orderId} 2", "GET /orders/history 1"))
            .body("contract.toConfirm", equalTo(List.of()))
            .body("checks.checks.find { it.check == 'openapi-valid' }.outcome", equalTo("passed"))
            .body("checks.deliverable", equalTo(true)).extract().jsonPath();

      Map<String, Object> id = field(preview, "request", "customer.id");
      assertEquals(List.of(true, 40, 40, false),
            List.of(id.get("required"), id.get("present"), id.get("of"), id.get("conflict")));
      Map<String, Object> email = field(preview, "request", "customer.email");
      assertEquals(List.of(false, 37, 40), List.of(email.get("required"), email.get("present"), email.get("of")));
      Map<String, Object> quantity = field(preview, "request", "quantity");
      assertEquals(true, quantity.get("conflict"));
      assertEquals(List.of(Map.of("type", "integer", "count", 38), Map.of("type", "string", "count", 2)),
            quantity.get("types"));
      Map<String, Object> holder = field(preview, "request", "holder");
      assertEquals(List.of(false, List.of(Map.of("type", "string", "count", 38))),
            List.of(holder.get("conflict"), holder.get("types")), "a masked value is a presence, never a type");

      OpenAPI api = read(preview.getString("contract.document"));
      assertEquals("3.1.0", api.getOpenapi());
      assertEquals(Set.of("/orders", "/orders/{orderId}", "/orders/history"), api.getPaths().keySet());
      assertEquals("orderId", api.getPaths().get("/orders/{orderId}").getGet().getParameters().getFirst().getName());
      Schema<?> request = api.getPaths().get("/orders").getPost().getRequestBody().getContent().get("application/json")
            .getSchema();
      Schema<?> customer = (Schema<?>) request.getProperties().get("customer");
      assertEquals(List.of("id"), customer.getRequired());
      Schema<?> conflict = (Schema<?>) request.getProperties().get("quantity");
      assertEquals(null, conflict.getTypes());
      assertEquals(List.of(Map.of("type", "integer", "count", 38), Map.of("type", "string", "count", 2)),
            conflict.getExtensions().get("x-foundry-type-conflict"));
   }

   // AC-03 — downloaded only as previewed (E1.10); §11 Données — no observed
   // value, credential or secret in it
   @Test
   @Order(3)
   void AC03_theDocumentIsDownloadedOnlyAsPreviewedAndCarriesNoObservedValue() {
      given().header("Accept-Language", "fr").queryParam("flow", FLOW).queryParam("previewed", "0".repeat(64))
            .get("/api/traffic/contracts/file").then().statusCode(409)
            .body("reason", equalTo("TrafficContractOutdated")).body("message", containsString("orders-svc"));
      JsonPath preview = given().queryParam("flow", FLOW).get("/api/traffic/contracts").then().statusCode(200).extract()
            .jsonPath();
      String document = preview.getString("contract.document");

      String file = given().queryParam("flow", FLOW).queryParam("previewed", preview.getString("digest"))
            .queryParam("until", preview.getInt("contract.observed")).get("/api/traffic/contracts/file").then()
            .statusCode(200).header("Content-Disposition", containsString("orders-svc.openapi.yaml")).extract()
            .asString();

      assertEquals(document, file);
      assertTrue(read(file).getPaths().get("/orders").getPost().getParameters().stream()
            .noneMatch(parameter -> parameter.getName().equals("api_key")), file);
      List.of(ContractFromTrafficSources.PASSWORD, ContractFromTrafficSources.KEY, "secret-of-ines", "***",
            "Lea Durand", "example.com", "C-1042", "O-7", "sk_live", "2024-01-31", "Observed in")
            .forEach(value -> assertFalse(file.contains(value), value));
      assertEquals(List.of(Map.of("kind", "unreadable", "count", 1), Map.of("kind", "name", "count", 4),
            Map.of("kind", "query-name", "count", 1)), preview.getList("contract.unread"));
      assertTrue(file.contains("additionalProperties"), file);
   }

   // E2.4, §11 Isolation — a flow the team space never observed, another team's
   // traffic: not found
   @Test
   @Order(4)
   @TestSecurity(user = "ines", roles = "binding-team")
   void anotherTeamSpaceFindsNoTrafficOfOrdersSvc() {
      given().queryParam("flow", FLOW).get("/api/traffic/contracts").then().statusCode(404)
            .body("reason", equalTo("TrafficFlowNotFound"))
            .body("message", equalTo("no traffic of orders-svc in this team space"));
      given().get("/api/traffic/contracts").then().statusCode(400);
   }

   @SuppressWarnings("unchecked")
   private static Map<String, Object> field(JsonPath preview, String place, String path) {
      List<Map<String, Object>> fields = preview.getList("contract.operations.find { it.method == 'POST' }.fields");
      return fields.stream().filter(field -> field.get("place").equals(place) && field.get("path").equals(path))
            .findFirst().orElseThrow(() -> new AssertionError("no field " + path + " in " + fields));
   }

   private static OpenAPI read(String document) {
      ParseOptions options = new ParseOptions();
      options.setResolve(false);
      SwaggerParseResult result = new OpenAPIV3Parser().readContents(document, null, options);
      assertEquals(List.of(), result.getMessages(), document);
      return result.getOpenAPI();
   }
}
