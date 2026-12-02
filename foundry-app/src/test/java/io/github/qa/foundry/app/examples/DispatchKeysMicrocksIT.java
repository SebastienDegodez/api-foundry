package io.github.qa.foundry.app.examples;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.microcks.testcontainers.MicrocksContainer;
import io.github.qa.foundry.app.shared.MicrocksHolder;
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
 * Every example Foundry writes for one operation is one Microcks can serve
 * (E1.2, PRD §5): Microcks dispatches {@code /pastry/{name}} on the path
 * parameter, so each example of an operation takes its own {@code name}. The
 * APIExamples file Foundry generates for API Pastry 2.0, with the four
 * techniques and the dictionaries of payments-team, is imported into the shared
 * containerised Microcks ({@link MicrocksHolder}); each example is then asked
 * for by its path and Microcks answers with that example's response. Needs
 * Docker (Testcontainers).
 */
@QuarkusTest
@TestSecurity(user = "claire", roles = "payments-team")
class DispatchKeysMicrocksIT {
   private static final String CONTRACT = "reference/api-pastry-2.0-dictionaries/api-pastry-2.0.yaml";
   private static final String PATCH = "PATCH /pastry/{name}";
   private static final YAMLMapper YAML = new YAMLMapper();
   private static final JsonMapper JSON = new JsonMapper();

   @Test
   void microcksServesEachPatchExampleAtItsOwnPath() throws Exception {
      JsonPath review = given().header("Accept-Language", "fr").accept(ContentType.JSON)
            .multiPart("contract", ReferenceDatasets.path(CONTRACT).toFile(), "application/yaml")
            .multiPart("technique", "nominal").multiPart("technique", "declared-error")
            .multiPart("technique", "boundary-values").multiPart("technique", "equivalence-partitions").when()
            .post("/api/proposals").then().statusCode(201).extract().jsonPath();
      String examplesFile = review.getString("files[0].content");
      JsonNode patches = YAML.readTree(examplesFile).path("operations").path(PATCH);

      Set<String> names = new TreeSet<>();
      List<String> examples = new ArrayList<>();
      patches.propertyNames().forEach(examples::add);
      examples.forEach(
            example -> names.add(patches.path(example).path("request").path("parameters").path("name").asString()));
      assertEquals(examples.size(), names.size(), "one name per PATCH example: " + names);

      MicrocksContainer microcks = imported(review.getString("files[0].path"), examplesFile);
      for (String example : examples) {
         JsonNode exchange = patches.path(example);
         String name = exchange.path("request").path("parameters").path("name").asString();
         Response served = given().urlEncodingEnabled(false)
               .baseUri(microcks.getRestMockEndpoint("API Pastry", "2.0").replace(" ", "+"))
               .contentType(ContentType.JSON).accept(ContentType.JSON)
               .body(body(exchange.path("request").path("body")).toString()).patch("/pastry/" + name);
         assertEquals(200, served.statusCode(),
               example + " at /pastry/" + name + ": " + served.asString() + " held " + held(microcks));
         assertEquals(body(exchange.path("response").path("body")), JSON.readTree(served.asString()),
               example + " served at /pastry/" + name);
      }
   }

   /** What Microcks holds for the operation: each example's dispatch criteria. */
   private static String held(MicrocksContainer microcks) {
      return given().baseUri(microcks.getHttpEndpoint()).urlEncodingEnabled(false).accept(ContentType.JSON)
            .get("/api/services/API%20Pastry:2.0?messages=true").asString();
   }

   /** A body the file writes as YAML, or as JSON text. */
   private static JsonNode body(JsonNode written) {
      return written.isString() ? JSON.readTree(written.asString()) : JSON.readTree(written.toString());
   }

   private static MicrocksContainer imported(String path, String examplesFile) {
      MicrocksContainer microcks = MicrocksHolder.microcks();
      try {
         Path folder = Files.createTempDirectory("dispatch-keys");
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
