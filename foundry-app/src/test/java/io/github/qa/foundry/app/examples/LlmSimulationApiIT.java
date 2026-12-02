package io.github.qa.foundry.app.examples;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertNotEquals;

import io.quarkus.test.junit.QuarkusTest;
import io.quarkus.test.security.TestSecurity;
import io.restassured.response.Response;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.Map;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * Foundry's own report on an OpenAI-compatible contract (story #83), through
 * the HTTP resources of foundry-app and the real adapters (swagger-parser
 * reader, message files): the notice of a stream the contract does not
 * describe. What the simulated LLM answers is proven by calling Microcks in
 * {@link LlmSimulationMicrocksIT}; the Gherkin scenarios run at the use-case
 * level in foundry-application (llm-simulation.feature).
 */
@QuarkusTest
@TestSecurity(user = "karim", roles = "payments-team")
class LlmSimulationApiIT {
   /** The last lines of the chat completion's 200 in {@code openai.yaml}. */
   private static final String CHAT_SUCCESS_TAIL = "                  completion_tokens: 10\n"
         + "                  total_tokens: 19";

   // S3_Karim n'obtient aucun exemple de streaming que le contrat ne décrit pas —
   // AC-03: the proposal reports the stream the chat completion offers and the
   // contract does not describe
   @Test
   void S3_theProposalReportsTheStreamTheContractDoesNotDescribe() {
      Response response = FoundryApi.generateExamples(ReferenceDatasets.path(ReferenceDatasets.OPENAI_CONTRACT));
      response.then().statusCode(201);

      assertEquals(
            List.of(Map.of("operation", "POST /chat/completions", "reason", "StreamingNotDescribed", "message",
                  "réponse en streaming non prise en charge : le contrat ne décrit pas le flux")),
            response.jsonPath().getList("notices"));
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
}
