package io.github.qa.foundry.app.values;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import io.restassured.response.Response;
import java.math.BigDecimal;
import java.math.BigInteger;
import java.net.URISyntaxException;
import java.nio.file.Path;
import java.util.List;
import java.util.UUID;
import org.junit.jupiter.api.Test;
import tools.jackson.databind.JsonNode;
import tools.jackson.databind.json.JsonMapper;
import tools.jackson.dataformat.yaml.YAMLMapper;

/**
 * The rules of story #16 that need the real adapters: the swagger-parser reader
 * of formats, patterns and bounds, the YAML writer of the examples file and the
 * {@code examples} key of {@code .foundry/config.yaml}. Their Gherkin scenarios
 * run at the use-case level in foundry-application. Team spaces are under
 * src/test/resources/team-spaces/; S2 has no dictionary (« sans exemple ni
 * dictionnaire », story #16 example 2), so it runs in no-dictionary-team since
 * payments-team's iban-fr.csv feeds rank 3 (story #55).
 */
@QuarkusTest
class ValueResolutionApiIT {
   private static final String ORDER = "reference/order-api-1.3-values/order-api-1.3.yaml";
   private static final String PASTRY = "reference/api-pastry-2.0-values/api-pastry-2.0.yaml";
   private static final YAMLMapper YAML = new YAMLMapper();
   private static final JsonMapper JSON = new JsonMapper();

   // S2_Karim obtient sans IA un email example.com et un IBAN à clé valide des
   // générateurs — AC-02, every format of the written file
   @Test
   @TestSecurity(user = "karim", roles = "no-dictionary-team")
   void S2_theWrittenFileHoldsAValueOfEachDeclaredFormatPatternAndRange() {
      JsonNode order = body(examplesFile(generate(ORDER)), "POST /orders", "request");

      assertTrue(order.path("reference").asString().matches("ORD-\\d{6}"), order.toString());
      assertEquals(4, UUID.fromString(order.path("id").asString()).version());
      assertTrue(order.path("createdAt").asString().matches("\\d{4}-\\d{2}-\\d{2}T\\d{2}:\\d{2}:00Z"));
      assertTrue(order.path("deliveryDate").asString().matches("\\d{4}-\\d{2}-\\d{2}"));
      assertTrue(between(order.path("quantity").decimalValue(), "1", "20"));
      BigDecimal total = order.path("total").decimalValue();
      assertTrue(between(total, "0.01", "999.99") && total.scale() <= 2, total.toString());
      assertTrue(order.path("tracking").asString().startsWith("https://example.com/"));
      assertTrue(order.path("clientIp").asString().startsWith("192.0.2."));
      assertTrue(order.path("customer").path("email").asString().endsWith("@example.com"));
      String iban = order.path("payment").path("iban").asString().replace(" ", "");
      String moved = iban.substring(4) + "1527" + iban.substring(2, 4);
      assertEquals(BigInteger.ONE, new BigInteger(moved).mod(BigInteger.valueOf(97)), iban);
      assertEquals("EUR", order.path("payment").path("currency").asString());
   }

   // S2 — AC-02, the origin each value cites in the review
   @Test
   @TestSecurity(user = "karim", roles = "no-dictionary-team")
   void S2_eachGeneratedValueCitesGeneratorsFormatV1() {
      generate(ORDER).then().body(
            "items.find { it.operation == 'POST /orders' }.values.find { it.path == 'request.body.payment.iban' }.origin",
            equalTo("generators.format v1"));
   }

   // S4_Karim retrouve les mêmes valeurs générées en relançant avec la graine 4211
   // inchangée — AC-04, the same file twice
   @Test
   @TestSecurity(user = "karim", roles = "payments-team")
   void S4_generatingTwiceWithTheSameSeedWritesTheSameFile() {
      assertEquals(examplesFile(generate(ORDER)), examplesFile(generate(ORDER)));
   }

   // S3_Karim obtient des exemples minimaux ou complets selon le mode choisi par
   // son équipe — AC-03, the examples key of .foundry/config.yaml
   @Test
   @TestSecurity(user = "karim", roles = "minimal-team")
   void S3_aRequiredOnlyTeamGetsTheRequiredFieldsOnly() {
      JsonNode pastry = body(examplesFile(generate(PASTRY)), "GET /pastry/{name}", "response");

      assertEquals(List.of("name", "price"), List.copyOf(pastry.propertyNames()));
   }

   // S3 — AC-03, complete when the configuration names no mode
   @Test
   @TestSecurity(user = "karim", roles = "payments-team")
   void S3_aTeamThatNamesNoModeGetsCompleteExamples() {
      JsonNode pastry = body(examplesFile(generate(PASTRY)), "GET /pastry/{name}", "response");

      assertEquals(List.of("name", "price", "description", "size", "status"), List.copyOf(pastry.propertyNames()));
   }

   // S3 — AC-03, a mode the PRD does not name is refused with its message
   @Test
   @TestSecurity(user = "karim", roles = "odd-mode-team")
   void S3_anUnknownModeIsRefusedWithItsMessage() {
      generate(PASTRY).then().statusCode(422).body("reason", equalTo("ExamplesModeNotSupported")).body("message",
            equalTo(
                  "mode d'exemples non pris en charge dans .foundry/config.yaml : minimal (required-only ou complete)"));
   }

   private static Response generate(String contract) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON)
            .multiPart("contract", resource(contract).toFile(), "application/yaml").when().post("/api/proposals");
   }

   private static String examplesFile(Response response) {
      JsonPath review = response.then().statusCode(201).extract().jsonPath();
      return review.getString("files[0].content");
   }

   private static JsonNode body(String examplesFile, String operation, String side) {
      JsonNode body = YAML.readTree(examplesFile).path("operations").path(operation).path("nominal").path(side)
            .path("body");
      return body.isString() ? JSON.readTree(body.asString()) : body;
   }

   private static boolean between(BigDecimal value, String minimum, String maximum) {
      return value.compareTo(new BigDecimal(minimum)) >= 0 && value.compareTo(new BigDecimal(maximum)) <= 0;
   }

   private static Path resource(String name) {
      try {
         return Path.of(ValueResolutionApiIT.class.getClassLoader().getResource(name).toURI());
      } catch (URISyntaxException e) {
         throw new IllegalStateException(name, e);
      }
   }
}
