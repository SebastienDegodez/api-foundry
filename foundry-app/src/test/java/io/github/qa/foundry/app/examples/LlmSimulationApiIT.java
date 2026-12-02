package io.github.qa.foundry.app.examples;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertNotEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.path.json.JsonPath;
import io.restassured.response.Response;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;
import tools.jackson.databind.JsonNode;
import tools.jackson.databind.json.JsonMapper;
import tools.jackson.dataformat.yaml.YAMLMapper;

/**
 * The rules of story #83 that need the real adapters of foundry-infrastructure
 * (swagger-parser reader, YAML writer, message files), proven through the HTTP
 * resources of foundry-app on the reference OpenAI-compatible contract
 * {@code openai.yaml}. Their Gherkin scenarios run at the use-case level in
 * foundry-application (llm-simulation.feature); the import into Microcks is
 * proven by {@link LlmSimulationMicrocksIT}.
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class LlmSimulationApiIT {
   private static final YAMLMapper YAML = new YAMLMapper();
   private static final JsonMapper JSON = new JsonMapper();
   /** The last lines of the chat completion's 200 in {@code openai.yaml}. */
   private static final String CHAT_SUCCESS_TAIL = "                  completion_tokens: 10\n"
         + "                  total_tokens: 19";
   private static final List<String> OPERATIONS = List.of("POST /chat/completions", "POST /embeddings", "GET /models",
         "GET /models/{model}");

   // S1_Karim obtient un exemple nominal pour chaque opération du contrat
   // compatible OpenAI — AC-01
   @Test
   void S1_everyOperationOfTheOpenAiCompatibleContractGetsANominalExampleConformingToItsSchema() {
      JsonPath review = generated();
      String file = review.getString("files[0].content");

      assertEquals("examples/openai-compatible-api-1.0.0.examples.yaml", review.getString("files[0].path"));
      assertEquals(OPERATIONS, ExamplesFiles.operationKeys(file));
      OPERATIONS.forEach(operation -> assertTrue(example(file, operation, "nominal").isObject(),
            operation + " has a nominal example"));
      ExamplesFiles.responseSchemaErrors(file, ReferenceDatasets.text(ReferenceDatasets.OPENAI_CONTRACT))
            .forEach((example, errors) -> assertTrue(errors.isEmpty(), example + " " + errors));
      assertEquals(List.of(), ExamplesFiles.v1alpha1Errors(file));

      JsonNode chat = example(file, "POST /chat/completions", "nominal");
      JsonNode message = body(chat.path("request")).path("messages").path(0);
      assertEquals("user", message.path("role").asString());
      assertEquals("Bonjour", message.path("content").asString());
      JsonNode choice = body(chat.path("response")).path("choices").path(0);
      assertEquals("assistant", choice.path("message").path("role").asString());
      assertEquals("Bonjour, que puis-je faire pour vous ?", choice.path("message").path("content").asString());
      assertEquals("stop", choice.path("finish_reason").asString());

      JsonNode embeddings = example(file, "POST /embeddings", "nominal");
      assertEquals("commande C-1042", body(embeddings.path("request")).path("input").asString());
      assertEquals(1536, body(embeddings.path("response")).path("data").path(0).path("embedding").size());

      JsonNode models = body(example(file, "GET /models", "nominal").path("response"));
      assertEquals("gpt-4o-mini", models.path("data").path(0).path("id").asString());
   }

   // S2_Karim obtient un exemple qui reproduit la réponse « quota dépassé » du
   // fournisseur — AC-02
   @Test
   void S2_theDeclared429OfTheChatCompletionGetsADeclaredErrorExample() {
      JsonPath review = generated();
      String file = review.getString("files[0].content");

      JsonNode quota = example(file, "POST /chat/completions", "declared-error-429");
      assertEquals("429", quota.path("response").path("status").asString());
      assertEquals("quota dépassé", body(quota.path("response")).path("error").path("message").asString());
      List<Map<String, Object>> items = review.getList("items");
      assertEquals(List.of("declared-error"),
            items.stream()
                  .filter(item -> "POST /chat/completions".equals(item.get("operation"))
                        && "declared-error-429".equals(item.get("itemName")))
                  .map(item -> item.get("technique")).toList());
   }

   // S3_Karim n'obtient aucun exemple de streaming que le contrat ne décrit pas —
   // AC-03
   @Test
   void S3_theUndescribedStreamOfTheChatCompletionGetsNoExampleAndIsReported() {
      JsonPath review = generated();
      String file = review.getString("files[0].content");

      YAML.readTree(file).path("operations").properties()
            .forEach(operation -> operation.getValue().properties().forEach(example -> {
               JsonNode request = body(example.getValue().path("request"));
               assertFalse(request.path("stream").asBoolean(false),
                     operation.getKey() + " " + example.getKey() + " asks for the stream");
               assertFalse("text/event-stream".equals(example.getValue().path("response").path("mediaType").asString()),
                     operation.getKey() + " " + example.getKey());
            }));
      assertEquals(
            List.of(Map.of("operation", "POST /chat/completions", "reason", "StreamingNotDescribed", "message",
                  "réponse en streaming non prise en charge : le contrat ne décrit pas le flux")),
            review.getList("notices"));
   }

   // S3 — the reader keeps every media type of a response: a chat completion
   // whose 200 also declares text/event-stream, after application/json, describes
   // its stream and is not reported
   @Test
   void S3_aStreamDescribedByASecondMediaTypeOfTheResponseIsNotReported(@TempDir Path folder) throws IOException {
      String contract = ReferenceDatasets.text(ReferenceDatasets.OPENAI_CONTRACT);
      String describedStream = contract.replace(CHAT_SUCCESS_TAIL, CHAT_SUCCESS_TAIL
            + "\n            text/event-stream:\n              schema:\n                type: string");
      assertNotEquals(contract, describedStream, "the chat completion's 200 declares text/event-stream");
      Path described = Files.writeString(folder.resolve("openai.yaml"), describedStream, StandardCharsets.UTF_8);

      Response response = FoundryApi.generateExamples(described);
      response.then().statusCode(201);

      assertEquals(List.of(), response.jsonPath().getList("notices"));
   }

   private static JsonPath generated() {
      Response response = FoundryApi.generateExamples(ReferenceDatasets.path(ReferenceDatasets.OPENAI_CONTRACT));
      response.then().statusCode(201);
      return response.jsonPath();
   }

   private static JsonNode example(String file, String operation, String name) {
      return YAML.readTree(file).path("operations").path(operation).path(name);
   }

   /** The body of a request or response, written as JSON text or as YAML. */
   private static JsonNode body(JsonNode exchange) {
      JsonNode body = exchange.path("body");
      return body.isString() ? JSON.readTree(body.asString()) : body;
   }
}
