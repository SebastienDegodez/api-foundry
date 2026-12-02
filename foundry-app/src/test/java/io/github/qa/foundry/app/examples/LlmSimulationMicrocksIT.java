package io.github.qa.foundry.app.examples;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.microcks.testcontainers.MicrocksContainer;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import io.restassured.specification.RequestSpecification;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import org.junit.jupiter.api.AfterAll;
import org.junit.jupiter.api.BeforeAll;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;
import org.testcontainers.utility.DockerImageName;

/**
 * Proof of story #83 AC-01 « le fichier APIExamples s'importe dans Microcks »:
 * the APIExamples file Foundry generates for the reference OpenAI-compatible
 * contract is imported into a containerised Microcks, as a secondary artifact
 * of that contract, and Microcks serves its examples in place of the model.
 * Needs Docker (Testcontainers).
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class LlmSimulationMicrocksIT {
   private static final DockerImageName MICROCKS = DockerImageName
         .parse("quay.io/microcks/microcks-uber:1.16.0-native");
   private static final String API = "OpenAI-compatible API";
   private static final String VERSION = "1.0.0";
   private static MicrocksContainer microcks;

   @BeforeAll
   static void startMicrocks() {
      microcks = new MicrocksContainer(MICROCKS);
      microcks.start();
   }

   @AfterAll
   static void stopMicrocks() {
      microcks.stop();
   }

   // S1_Karim obtient un exemple nominal pour chaque opération du contrat
   // compatible OpenAI — AC-01, import into Microcks
   @Test
   void S1_microcksServesTheGeneratedExamplesOfTheOpenAiCompatibleContract(@TempDir Path folder) throws Exception {
      importGeneratedExamples(folder);

      JsonPath completion = mock().contentType(ContentType.JSON)
            .body("{\"model\":\"gpt-4o-mini\",\"messages\":[{\"role\":\"user\",\"content\":\"Bonjour\"}]}")
            .post("/chat/completions").then().statusCode(200).extract().jsonPath();
      assertEquals("Bonjour, que puis-je faire pour vous ?", completion.getString("choices[0].message.content"));
      assertEquals("stop", completion.getString("choices[0].finish_reason"));

      JsonPath embedding = mock().contentType(ContentType.JSON)
            .body("{\"model\":\"text-embedding-3-small\",\"input\":\"commande C-1042\"}").post("/embeddings").then()
            .statusCode(200).extract().jsonPath();
      assertEquals(1536, embedding.getList("data[0].embedding").size());

      assertEquals("gpt-4o-mini",
            mock().get("/models").then().statusCode(200).extract().jsonPath().getString("data[0].id"));
      assertEquals("gpt-4o-mini",
            mock().get("/models/gpt-4o-mini").then().statusCode(200).extract().jsonPath().getString("id"));
   }

   // S2_Karim obtient un exemple qui reproduit la réponse « quota dépassé » du
   // fournisseur — AC-02, served by Microcks where a request tells it apart: the
   // declared-error-429 example of « read a model » names a model absent from the
   // contract
   @Test
   void S2_microcksServesTheDeclared429OfTheProvider(@TempDir Path folder) throws Exception {
      importGeneratedExamples(folder);

      assertEquals("quota dépassé", mock().get("/models/unknown-model-429").then().statusCode(429).extract().jsonPath()
            .getString("error.message"));
   }

   /**
    * Generates the APIExamples file of the reference contract with Foundry, then
    * imports the contract and that file into Microcks.
    */
   private static void importGeneratedExamples(Path folder) throws Exception {
      Path examples = folder.resolve("openai-compatible-api-1.0.0.examples.yaml");
      Files.writeString(examples, FoundryApi.generateExamples(ReferenceDatasets.path(ReferenceDatasets.OPENAI_CONTRACT))
            .then().statusCode(201).extract().jsonPath().getString("files[0].content"), StandardCharsets.UTF_8);
      microcks.importAsMainArtifact(ReferenceDatasets.path(ReferenceDatasets.OPENAI_CONTRACT).toFile());
      microcks.importAsSecondaryArtifact(examples.toFile());
   }

   private static RequestSpecification mock() {
      // Microcks names the API in the path with « + » between words: sent as is.
      return given().urlEncodingEnabled(false).baseUri(microcks.getRestMockEndpoint(API, VERSION).replace(" ", "+"))
            .accept(ContentType.JSON);
   }
}
