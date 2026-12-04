package io.github.qa.foundry.app.examples;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import io.restassured.response.Response;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.ArrayList;
import java.util.List;
import java.util.Set;
import java.util.TreeSet;
import org.junit.jupiter.api.Test;
import tools.jackson.databind.JsonNode;
import tools.jackson.databind.json.JsonMapper;
import tools.jackson.dataformat.yaml.YAMLMapper;

/**
 * Every state example Foundry writes with « transitions d'états » is one
 * Microcks can serve (E3.5, PRD §5): Microcks dispatches
 * {@code GET /orders/{orderId}} on the path parameter, so each state takes its
 * own {@code orderId}. The APIExamples file generated for Order API 2.0 is
 * imported into the shared containerised Microcks ({@link MicrocksHolder});
 * each state is then asked for by its path and Microcks answers that state.
 * Needs Docker (Testcontainers).
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "lifecycle-team")
class StateExamplesMicrocksIT {
   private static final String CONTRACT = "reference/order-api-2.0-lifecycle/order-api-2.0.yaml";
   private static final String READ = "GET /orders/{orderId}";
   private static final YAMLMapper YAML = new YAMLMapper();
   private static final JsonMapper JSON = new JsonMapper();

   @Test
   void microcksServesEachStateAtItsOwnPath() {
      JsonPath review = given().accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(CONTRACT).toFile(), "application/yaml")
            .multiPart("technique", "state-transitions").when().post("/api/proposals").then().statusCode(201).extract()
            .jsonPath();
      String examplesFile = review.getString("files[0].content");
      JsonNode reads = YAML.readTree(examplesFile).path("operations").path(READ);
      List<String> examples = new ArrayList<>();
      reads.propertyNames().forEach(examples::add);
      Set<String> orders = new TreeSet<>();
      examples.forEach(example -> orders.add(orderId(reads.path(example))));
      assertEquals(3, examples.size(), examples.toString());
      assertEquals(examples.size(), orders.size(), "one orderId per state: " + orders);

      SharedMicrocks microcks = imported(review.getString("files[0].path"), examplesFile);
      List<String> served = new ArrayList<>();
      for (String example : examples) {
         String order = orderId(reads.path(example));
         Response answer = given().urlEncodingEnabled(false)
               .baseUri(microcks.getRestMockEndpoint("Order API", "2.0").replace(" ", "+")).accept(ContentType.JSON)
               .get("/orders/" + order);
         assertEquals(200, answer.statusCode(), example + " at /orders/" + order + ": " + answer.asString());
         served.add(JSON.readTree(answer.asString()).path("status").asString());
      }
      assertEquals(List.of("PENDING", "PAID", "SHIPPED"), served);
   }

   private static String orderId(JsonNode exchange) {
      return exchange.path("request").path("parameters").path("orderId").asString();
   }

   private static SharedMicrocks imported(String path, String examplesFile) {
      SharedMicrocks microcks = MicrocksHolder.microcks();
      try {
         Path folder = Files.createTempDirectory("state-examples");
         Path examples = Files.writeString(folder.resolve(Path.of(path).getFileName()), examplesFile,
               StandardCharsets.UTF_8);
         microcks.importAsMainArtifact(ReferenceDatasets.path(CONTRACT).toFile());
         microcks.importAsSecondaryArtifact(examples.toFile());
      } catch (IOException e) {
         throw new UncheckedIOException(e);
      } catch (Exception e) {
         throw new IllegalStateException("import into Microcks", e);
      }
      return microcks;
   }
}
