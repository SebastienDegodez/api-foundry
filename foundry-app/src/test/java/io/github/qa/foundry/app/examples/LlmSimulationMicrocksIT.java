package io.github.qa.foundry.app.examples;

import static io.restassured.RestAssured.given;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.app.shared.MicrocksHolder;
import io.github.qa.foundry.app.shared.SharedMicrocks;
import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.http.ContentType;
import io.restassured.path.json.JsonPath;
import io.restassured.response.Response;
import io.restassured.specification.RequestSpecification;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;

/**
 * What the simulated LLM answers (story #83), proven by calling Microcks: the
 * APIExamples file Foundry generates for the reference OpenAI-compatible
 * contract {@code openai.yaml} is imported into the shared containerised
 * Microcks ({@link MicrocksHolder}) as a secondary artifact of that contract,
 * then the tests call the mock as Karim's application would call the model. The
 * contract gives its examples with {@code example}, which Microcks does not
 * turn into mocks: every answer served comes from Foundry's file. The Gherkin
 * scenarios run at the use-case level in foundry-application
 * (llm-simulation.feature); Foundry's own report (the notice of the stream the
 * contract does not describe) is proven by {@link LlmSimulationApiIT}. Needs
 * Docker (Testcontainers).
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class LlmSimulationMicrocksIT {
   private static final String API = "OpenAI-compatible API";
   private static final String VERSION = "1.0.0";
   private static final String CHAT_COMPLETION = "POST /chat/completions";
   private static final String CHAT_REQUEST = "{\"model\":\"gpt-4o-mini\",\"messages\":[{\"role\":\"user\","
         + "\"content\":\"Bonjour\"}]}";
   private static final String JSON_MEDIA_TYPE = "application/json";
   private static boolean imported;

   // Walking skeleton of S1_Karim obtient un exemple nominal pour chaque
   // opération du contrat compatible OpenAI — AC-01: Microcks serves, for every
   // operation, the nominal answer of the model, conforming to the contract's
   // response schema
   @Test
   void S1_microcksServesAChatCompletionEmbeddingsAndModelsConformingToTheContract() {
      JsonPath completion = served(CHAT_COMPLETION, "200",
            mock().contentType(ContentType.JSON).body(CHAT_REQUEST).post("/chat/completions"));
      assertEquals("assistant", completion.getString("choices[0].message.role"));
      assertEquals("Bonjour, que puis-je faire pour vous ?", completion.getString("choices[0].message.content"));
      assertEquals("stop", completion.getString("choices[0].finish_reason"));

      JsonPath embedding = served("POST /embeddings", "200", mock().contentType(ContentType.JSON)
            .body("{\"model\":\"text-embedding-3-small\",\"input\":\"commande C-1042\"}").post("/embeddings"));
      assertEquals(1536, embedding.getList("data[0].embedding").size());

      assertEquals("gpt-4o-mini", served("GET /models", "200", mock().get("/models")).getString("data[0].id"));
      assertEquals("gpt-4o-mini",
            served("GET /models/{model}", "200", mock().get("/models/gpt-4o-mini")).getString("id"));
   }

   // S2_Karim obtient un exemple qui reproduit la réponse « quota dépassé » du
   // fournisseur — AC-02: Microcks holds the 429 of the chat completion, and
   // serves it where a request tells it apart from the nominal one. The chat
   // completion's 429 example sends the nominal request (the contract gives no
   // other), so Microcks answers that request with the nominal; « read a model »
   // names a model absent from the contract in its 429 example, and Microcks
   // dispatches on it.
   @Test
   void S2_microcksServesTheDeclared429QuotaErrorOfTheProvider() {
      List<Map<String, Object>> quota = exchanges(CHAT_COMPLETION).stream()
            .filter(exchange -> "429".equals(response(exchange).get("status"))).toList();
      assertEquals(1, quota.size(), "Microcks holds one 429 for the chat completion");
      assertEquals(JSON_MEDIA_TYPE, response(quota.getFirst()).get("mediaType"));
      String quotaBody = (String) response(quota.getFirst()).get("content");
      assertEquals(List.of(),
            ExamplesFiles.responseSchemaErrors(contract(), CHAT_COMPLETION, "429", JSON_MEDIA_TYPE, quotaBody));
      assertEquals("quota dépassé", JsonPath.from(quotaBody).getString("error.message"));

      JsonPath served = served("GET /models/{model}", "429", mock().get("/models/unknown-model-429"));
      assertEquals("quota dépassé", served.getString("error.message"));
      assertEquals("insufficient_quota", served.getString("error.type"));
   }

   // S3_Karim n'obtient aucun exemple de streaming que le contrat ne décrit pas —
   // AC-03: Microcks holds no streaming exchange for the chat completion, and a
   // request that asks for the stream gets no event stream
   @Test
   void S3_microcksServesNoStreamingResponseTheContractDoesNotDescribe() {
      exchanges(CHAT_COMPLETION).forEach(exchange -> {
         String request = String.valueOf(request(exchange).get("content"));
         assertFalse(Boolean.TRUE.equals(JsonPath.from(request).get("stream")),
               "a held request asks for the stream: " + request);
         assertEquals(JSON_MEDIA_TYPE, response(exchange).get("mediaType"));
      });

      Response streamRequest = mock().contentType(ContentType.JSON).accept("text/event-stream, application/json").body(
            "{\"model\":\"gpt-4o-mini\",\"stream\":true,\"messages\":[{\"role\":\"user\",\"content\":\"Bonjour\"}]}")
            .post("/chat/completions");
      assertTrue(streamRequest.contentType().startsWith(JSON_MEDIA_TYPE),
            "no event stream is served: " + streamRequest.contentType());
      served(CHAT_COMPLETION, "200", streamRequest);
   }

   /**
    * A Microcks answer: its status, and its body conforming to the response schema
    * the contract declares for that operation and status.
    */
   private static JsonPath served(String operation, String status, Response response) {
      response.then().statusCode(Integer.parseInt(status));
      String body = response.asString();
      assertEquals(List.of(), ExamplesFiles.responseSchemaErrors(contract(), operation, status, JSON_MEDIA_TYPE, body),
            operation + " " + status + " served " + body);
      return JsonPath.from(body);
   }

   /**
    * The request and response pairs Microcks holds for an operation, as its API
    * lists them.
    */
   private static List<Map<String, Object>> exchanges(String operation) {
      return given().baseUri(microcks().getHttpEndpoint()).urlEncodingEnabled(false).accept(ContentType.JSON)
            .get("/api/services/" + API.replace(" ", "%20") + ":" + VERSION + "?messages=true").then().statusCode(200)
            .extract().jsonPath().getList("messagesMap.'" + operation + "'");
   }

   @SuppressWarnings("unchecked")
   private static Map<String, Object> request(Map<String, Object> exchange) {
      return (Map<String, Object>) exchange.get("request");
   }

   @SuppressWarnings("unchecked")
   private static Map<String, Object> response(Map<String, Object> exchange) {
      return (Map<String, Object>) exchange.get("response");
   }

   private static RequestSpecification mock() {
      // Microcks names the API in the path with « + » between words: sent as is.
      return given().urlEncodingEnabled(false).baseUri(microcks().getRestMockEndpoint(API, VERSION).replace(" ", "+"))
            .accept(ContentType.JSON);
   }

   /**
    * The shared Microcks, with the reference contract and the APIExamples file
    * Foundry generates for it imported once. Called from the tests, not from a
    * {@code @BeforeAll}: Foundry answers only an authenticated team member, and
    * {@code @TestSecurity} holds for test methods.
    */
   private static synchronized SharedMicrocks microcks() {
      SharedMicrocks microcks = MicrocksHolder.microcks();
      if (!imported) {
         JsonPath review = FoundryApi.generateExamples(ReferenceDatasets.path(ReferenceDatasets.OPENAI_CONTRACT)).then()
               .statusCode(201).extract().jsonPath();
         String examplesFile = review.getString("files[0].content");
         assertEquals(List.of(), ExamplesFiles.v1alpha1Errors(examplesFile));
         try {
            Path folder = Files.createTempDirectory("llm-simulation");
            Path examples = Files.writeString(folder.resolve(Path.of(review.getString("files[0].path")).getFileName()),
                  examplesFile, StandardCharsets.UTF_8);
            microcks.importAsMainArtifact(ReferenceDatasets.path(ReferenceDatasets.OPENAI_CONTRACT).toFile());
            microcks.importAsSecondaryArtifact(examples.toFile());
         } catch (IOException e) {
            throw new UncheckedIOException(e);
         } catch (Exception e) {
            throw new IllegalStateException("import into Microcks", e);
         }
         imported = true;
      }
      return microcks;
   }

   private static String contract() {
      return ReferenceDatasets.text(ReferenceDatasets.OPENAI_CONTRACT);
   }
}
