package io.github.qa.foundry.app.dictionaries;

import static io.restassured.RestAssured.given;
import static org.hamcrest.Matchers.equalTo;
import static org.hamcrest.Matchers.hasItem;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.response.Response;
import java.net.URISyntaxException;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;
import tools.jackson.databind.JsonNode;
import tools.jackson.dataformat.yaml.YAMLMapper;

/**
 * The rules of story #55 that need the real adapters: the CSV and YAML files of
 * .foundry/dictionaries/ read from disk, the swagger-parser reader and the
 * written examples file. Their Gherkin scenarios run at the use-case level in
 * foundry-application. payments-team holds iban-fr.csv, pastry-names.csv,
 * prices.csv and vat-numbers.yaml; odd-dictionary-team holds a YAML plain list.
 */
@QuarkusTest
class DictionariesApiIT {
   private static final String PASTRY = "reference/api-pastry-2.0-dictionaries/api-pastry-2.0.yaml";
   private static final String ORDER = "reference/order-api-1.3-values/order-api-1.3.yaml";
   private static final YAMLMapper YAML = new YAMLMapper();

   // Walking skeleton of S1_Claire obtient des noms de pâtisserie tirés de
   // pastry-names.csv, avec l'origine qui nomme le fichier — AC-01, the name
   // written in the examples file
   @Test
   @TestSecurity(user = "claire", roles = "payments-team")
   void S1_theWrittenFileHoldsANameOfPastryNamesCsv() {
      Response generated = generate(PASTRY);
      generated.then().statusCode(201).body(
            "items.find { it.operation == 'PATCH /pastry/{name}' }.values.find { it.path == 'request.body.name' }.origin",
            equalTo("dictionary pastry-names.csv"));
      String file = generated.jsonPath().getString("files[0].content");
      JsonNode pastry = YAML.readTree(file).path("operations").path("GET /pastry/{name}").path("nominal")
            .path("response").path("body");
      String name = (pastry.isString() ? YAML.readTree(pastry.asString()) : pastry).path("name").asString();
      assertTrue(List.of("Millefeuille", "Eclair", "Paris-Brest").contains(name), name);
   }

   // S1 — AC-01, a CSV dictionary on a field of Order API 1.3 cites its file
   @Test
   @TestSecurity(user = "claire", roles = "payments-team")
   void S1_theIbanOfAnOrderComesFromIbanFrCsv() {
      generate(ORDER).then().statusCode(201).body(
            "items.find { it.operation == 'POST /orders' }.values.find { it.path == 'request.body.payment.iban' }.origin",
            equalTo("dictionary iban-fr.csv"));
   }

   // S3_Claire voit vat-numbers.yaml signalé inutilisé car l'Order API 1.3 n'a
   // pas de champ vatNumber — AC-03, the YAML file read from disk
   @Test
   @TestSecurity(user = "claire", roles = "payments-team")
   void S3_vatNumbersYamlIsReportedUnusedWithItsField() {
      generate(ORDER).then().statusCode(201).body("notes",
            hasItem(Map.of("reason", "UnusedDictionary", "parameters", List.of("vat-numbers.yaml", "vatNumber"))));
   }

   // A dictionary of another shape than one CSV column or one YAML key is refused
   // with its message (teamcontext.md § Refusals)
   @Test
   @TestSecurity(user = "claire", roles = "odd-dictionary-team")
   void aDictionaryWithoutTargetedFieldIsRefusedWithItsMessage() {
      generate(PASTRY).then().statusCode(422).body("reason", equalTo("DictionaryNotReadable")).body("message",
            equalTo("dictionnaire cities.yaml illisible dans .foundry/dictionaries : un nom de champ, puis une valeur"
                  + " par ligne ou par élément de liste"));
   }

   private static Response generate(String contract) {
      return given().header("Accept-Language", "fr").accept(ContentType.JSON)
            .multiPart("contract", resource(contract).toFile(), "application/yaml").when().post("/api/proposals");
   }

   private static Path resource(String name) {
      try {
         return Path.of(DictionariesApiIT.class.getClassLoader().getResource(name).toURI());
      } catch (URISyntaxException e) {
         throw new IllegalStateException(name, e);
      }
   }
}
