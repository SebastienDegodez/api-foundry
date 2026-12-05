package io.github.qa.foundry.app.aiproviders;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.design.port.AiAnswer;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.AskedField;
import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.EnabledSpaces;
import io.github.qa.foundry.infrastructure.ai.OpenAiCompatibleEngine;
import java.io.IOException;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import java.time.Instant;
import java.util.List;
import java.util.Optional;
import java.util.Set;
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.TimeUnit;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * The OpenAI-compatible engine against an endpoint simulated by a real Microcks
 * ({@link OpenAiSimulation}, PRD §11 Tests): its answer, and every failure of a
 * provider read as no answer, never an error (E4.5), a redirect included; the
 * key sent as a Bearer token. The request's model picks Microcks' answer, and
 * the keyed service answers only the right key. Needs Docker (Testcontainers).
 */
class OpenAiCompatibleEngineIT {
   private static final AiProvider OPENAI = new AiProvider("openai");
   private static final AiQuestion PRICE = new AiQuestion(OPENAI, List.of(new AskedField("POST /pastry",
         "request.body.price", "price", "{\"type\":\"number\",\"minimum\":0.50,\"multipleOf\":0.50}")));
   private static final Duration TIMEOUT = Duration.ofSeconds(10);

   @TempDir
   Path keys;

   @Test
   void answersWithTheModelVersionOfTheProviderAndOneValuePerGap() {
      Optional<AiAnswer> answer = engine("gpt-4o-mini", TIMEOUT).fill(PRICE);

      assertEquals("gpt-4o-mini", answer.orElseThrow().model());
      assertEquals(List.of(Optional.of("12.50")), answer.orElseThrow().values());
   }

   @Test
   void aQuotaExceededIsNoAnswer() {
      assertEquals(Optional.empty(), engine("quota-model", TIMEOUT).fill(PRICE));
   }

   @Test
   void aFailureOfTheProviderIsNoAnswer() {
      assertEquals(Optional.empty(), engine("failing-model", TIMEOUT).fill(PRICE));
   }

   @Test
   void aNumberOfABillionDigitsIsNoValue() {
      assertEquals(List.of(Optional.empty()), engine("huge-model", TIMEOUT).fill(PRICE).orElseThrow().values());
   }

   @Test
   void proseIsNoAnswer() {
      assertEquals(Optional.empty(), engine("prose-model", TIMEOUT).fill(PRICE));
   }

   @Test
   void anEndpointLaterThanTheTimeoutIsNoAnswerWithinTheTimeout() {
      OpenAiCompatibleEngine slow = new OpenAiCompatibleEngine(OpenAiSimulation.url(OpenAiSimulation.SLOW_SERVICE),
            "gpt-4o-mini", Optional.empty(), EnabledSpaces.every(), Duration.ofMillis(500), 1);
      Instant start = Instant.now();

      assertEquals(Optional.empty(), slow.fill(PRICE));
      assertTrue(Duration.between(start, Instant.now()).compareTo(Duration.ofSeconds(2)) < 0,
            "answered after " + Duration.between(start, Instant.now()));
   }

   @Test
   void answersNothingBeyondItsConcurrentCallsWithoutWaiting() throws Exception {
      OpenAiCompatibleEngine one = new OpenAiCompatibleEngine(OpenAiSimulation.url(OpenAiSimulation.SLOW_SERVICE),
            "gpt-4o-mini", Optional.empty(), EnabledSpaces.every(), TIMEOUT, 1);
      CompletableFuture<Optional<AiAnswer>> first = CompletableFuture.supplyAsync(() -> one.fill(PRICE));
      Thread.sleep(500);
      Instant start = Instant.now();

      assertEquals(Optional.empty(), one.fill(PRICE));
      assertTrue(Duration.between(start, Instant.now()).compareTo(Duration.ofSeconds(1)) < 0);
      assertEquals("gpt-4o-mini", first.get(TIMEOUT.toSeconds(), TimeUnit.SECONDS).orElseThrow().model());
   }

   @Test
   void aRedirectIsNoAnswerItsBodyNeverRead() throws IOException, InterruptedException {
      HttpResponse<String> redirect = HttpClient.newBuilder().followRedirects(HttpClient.Redirect.NEVER).build()
            .send(HttpRequest
                  .newBuilder(URI.create(OpenAiSimulation.url(OpenAiSimulation.SERVICE) + "/chat/completions"))
                  .header("Content-Type", "application/json")
                  .POST(HttpRequest.BodyPublishers.ofString(
                        "{\"model\": \"redirect-model\", \"messages\": [{\"role\": \"user\", \"content\": \"1.\"}]}"))
                  .build(), HttpResponse.BodyHandlers.ofString());
      assertEquals(302, redirect.statusCode());
      assertEquals(Optional.of("https://elsewhere.example.com/v1/chat/completions"),
            redirect.headers().firstValue("Location"), "the simulation answers no redirect");
      assertTrue(redirect.body().contains("12.50"), "the redirect's body holds no completion: " + redirect.body());

      assertEquals(Optional.empty(), engine("redirect-model", TIMEOUT).fill(PRICE));
   }

   @Test
   void theKeyOfItsFileTravelsAsABearerTokenOverTheLoopbackInterface() throws IOException {
      assertTrue(
            Set.of("localhost", "127.0.0.1").contains(OpenAiSimulation.url(OpenAiSimulation.KEYED_SERVICE).getHost()),
            "the simulation is not on the loopback interface: " + OpenAiSimulation.url(OpenAiSimulation.KEYED_SERVICE));

      Optional<AiAnswer> keyed = keyed(OpenAiSimulation.KEY + "\n").fill(PRICE);

      assertEquals(List.of(Optional.of("12.50")), keyed.orElseThrow().values());
      assertEquals(Optional.empty(), keyed("another-key").fill(PRICE));
      assertEquals(Optional.empty(),
            engine(OpenAiSimulation.KEYED_SERVICE, "gpt-4o-mini", Optional.empty()).fill(PRICE));
   }

   @Test
   void aKeyNeverTravelsOverPlainHttpOutsideTheLoopbackInterface() {
      assertThrows(IllegalArgumentException.class,
            () -> new OpenAiCompatibleEngine(URI.create("http://llm.example.com/v1"), "gpt-4o-mini",
                  Optional.of(Path.of("src/test/resources/ai/copilot")), EnabledSpaces.every(), TIMEOUT, 1));
   }

   private static OpenAiCompatibleEngine engine(String model, Duration timeout) {
      return new OpenAiCompatibleEngine(OpenAiSimulation.url(OpenAiSimulation.SERVICE), model, Optional.empty(),
            EnabledSpaces.every(), timeout, 1);
   }

   private OpenAiCompatibleEngine keyed(String key) throws IOException {
      Path file = Files.writeString(keys.resolve("key-" + key.strip()), key);
      return engine(OpenAiSimulation.KEYED_SERVICE, "gpt-4o-mini", Optional.of(file));
   }

   private static OpenAiCompatibleEngine engine(String service, String model, Optional<Path> key) {
      return new OpenAiCompatibleEngine(OpenAiSimulation.url(service), model, key, EnabledSpaces.every(), TIMEOUT, 1);
   }
}
