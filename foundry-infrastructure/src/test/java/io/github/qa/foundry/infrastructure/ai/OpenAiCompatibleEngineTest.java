package io.github.qa.foundry.infrastructure.ai;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.AskedField;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import io.github.qa.foundry.application.design.port.EngineConnection;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.EnabledSpaces;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.IOException;
import java.net.URI;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import java.util.List;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.ValueSource;

/**
 * The settings of the OpenAI-compatible engine (E4.5, story #57): only the
 * instance's, its key never sent in clear nor shown. Its exchanges with an
 * endpoint are proven against Microcks by OpenAiCompatibleEngineIT of
 * foundry-app.
 */
class OpenAiCompatibleEngineTest {
   private static final Duration TIMEOUT = Duration.ofSeconds(1);
   private static final EnabledSpaces PAYMENTS = EnabledSpaces.only(List.of(new TeamSpaceId("payments-team")));
   private static final AiQuestion PRICE = new AiQuestion(new AiProvider("openai"),
         List.of(new AskedField("POST /pastry", "request.body.price", "price", "{\"type\":\"number\"}")));

   @TempDir
   Path folder;

   @Test
   void isEnabledWithItsModelTheSpacesItServesAndWhereItsKeyComesFrom() throws IOException {
      Path key = Files.writeString(folder.resolve("key"), "sk-test-0123456789\n");

      OpenAiCompatibleEngine engine = new OpenAiCompatibleEngine(URI.create("https://api.openai.com/v1/"),
            "gpt-4o-mini", Optional.of(key), PAYMENTS, TIMEOUT, 1);

      assertEquals(List.of(new EnabledEngine(new AiProvider("openai"), "gpt-4o-mini", PAYMENTS,
            new EngineConnection("https://api.openai.com/v1/", key.toString()))), engine.enabled());
      assertTrue(engine.enabled().toString().indexOf("sk-test") < 0, "the key is shown");
   }

   @Test
   void plainHttpIsAcceptedWithoutKeyOrOnTheLoopbackInterface() throws IOException {
      Path key = Files.writeString(folder.resolve("key"), "sk-test");

      assertEquals(1, new OpenAiCompatibleEngine(URI.create("http://ollama.models.svc:11434/v1"), "llama3.1:8b",
            Optional.empty(), PAYMENTS, TIMEOUT, 1).enabled().size());
      assertEquals(1, new OpenAiCompatibleEngine(URI.create("http://localhost:8080/v1"), "gpt-4o-mini",
            Optional.of(key), PAYMENTS, TIMEOUT, 1).enabled().size());
   }

   @ParameterizedTest
   @ValueSource(strings = {"http://llm.example.com/v1", "ftp://llm.example.com/v1",
         "https://user:pass@llm.example.com/v1", "https://llm.example.com/v1?redirect=http://evil",
         "https://llm.example.com/v1#x", "/v1"})
   void aUrlThatWouldLeakTheKeyOrIsNoEndpointStopsTheStart(String url) throws IOException {
      Path key = Files.writeString(folder.resolve("key"), "sk-test");

      assertThrows(IllegalArgumentException.class,
            () -> new OpenAiCompatibleEngine(URI.create(url), "gpt-4o-mini", Optional.of(key), PAYMENTS, TIMEOUT, 1));
   }

   @ParameterizedTest
   @ValueSource(strings = {"", "gpt 4; rm -rf", "-model"})
   void aModelThatIsNotAModelNameStopsTheStart(String model) {
      assertThrows(IllegalArgumentException.class,
            () -> new OpenAiCompatibleEngine(URI.create("https://api.openai.com/v1"), model, Optional.empty(), PAYMENTS,
                  TIMEOUT, 1));
      assertThrows(IllegalArgumentException.class,
            () -> new OpenAiCompatibleEngine(URI.create("https://api.openai.com/v1"), null, Optional.empty(), PAYMENTS,
                  TIMEOUT, 1));
   }

   @Test
   void aKeyFileThatHoldsNoKeyStopsTheStart() throws IOException {
      URI url = URI.create("https://api.openai.com/v1");

      assertThrows(IllegalArgumentException.class, () -> new OpenAiCompatibleEngine(url, "gpt-4o-mini",
            Optional.of(folder.resolve("absent")), PAYMENTS, TIMEOUT, 1));
      assertThrows(IllegalArgumentException.class, () -> new OpenAiCompatibleEngine(url, "gpt-4o-mini",
            Optional.of(Files.writeString(folder.resolve("empty"), "  \n")), PAYMENTS, TIMEOUT, 1));
      assertThrows(IllegalArgumentException.class, () -> new OpenAiCompatibleEngine(url, "gpt-4o-mini",
            Optional.of(Files.writeString(folder.resolve("long"), "k".repeat(5000))), PAYMENTS, TIMEOUT, 1));
      assertThrows(IllegalArgumentException.class, () -> new OpenAiCompatibleEngine(url, "gpt-4o-mini",
            Optional.of(Files.writeString(folder.resolve("two"), "sk-one\nsk-two")), PAYMENTS, TIMEOUT, 1));
   }

   @Test
   void answersOnlyForItsProvider() {
      OpenAiCompatibleEngine engine = new OpenAiCompatibleEngine(URI.create("http://localhost:1/v1"), "gpt-4o-mini",
            Optional.empty(), PAYMENTS, TIMEOUT, 1);

      assertEquals(Optional.empty(), engine.fill(new AiQuestion(new AiProvider("copilot-cli"), PRICE.fields())));
   }

   @Test
   void anEndpointThatCannotBeReachedIsNoAnswer() {
      OpenAiCompatibleEngine engine = new OpenAiCompatibleEngine(URI.create("http://localhost:1/v1"), "gpt-4o-mini",
            Optional.empty(), PAYMENTS, TIMEOUT, 1);

      assertEquals(Optional.empty(), engine.fill(PRICE));
   }

   @Test
   void aKeyRemovedSinceTheStartIsNoAnswer() throws IOException {
      Path key = Files.writeString(folder.resolve("key"), "sk-test");
      OpenAiCompatibleEngine engine = new OpenAiCompatibleEngine(URI.create("http://localhost:1/v1"), "gpt-4o-mini",
            Optional.of(key), PAYMENTS, TIMEOUT, 1);
      Files.delete(key);

      assertEquals(Optional.empty(), engine.fill(PRICE));
   }
}
