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
import java.net.URI;
import java.time.Duration;
import java.time.Instant;
import java.util.List;
import java.util.Optional;
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.TimeUnit;
import org.junit.jupiter.api.Test;

/**
 * The OpenAI-compatible engine against an endpoint simulated by a real Microcks
 * ({@link OpenAiSimulation}, PRD §11 Tests): its answer, and every failure of a
 * provider read as no answer, never an error (E4.5). The request's model picks
 * Microcks' answer. Needs Docker (Testcontainers).
 */
class OpenAiCompatibleEngineIT {
   private static final AiProvider OPENAI = new AiProvider("openai");
   private static final AiQuestion PRICE = new AiQuestion(OPENAI, List.of(new AskedField("POST /pastry",
         "request.body.price", "price", "{\"type\":\"number\",\"minimum\":0.50,\"multipleOf\":0.50}")));
   private static final Duration TIMEOUT = Duration.ofSeconds(10);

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
   void aKeyNeverTravelsOverPlainHttpOutsideTheLoopbackInterface() {
      assertThrows(IllegalArgumentException.class,
            () -> new OpenAiCompatibleEngine(URI.create("http://llm.example.com/v1"), "gpt-4o-mini",
                  Optional.of(java.nio.file.Path.of("src/test/resources/ai/copilot")), EnabledSpaces.every(), TIMEOUT,
                  1));
   }

   private static OpenAiCompatibleEngine engine(String model, Duration timeout) {
      return new OpenAiCompatibleEngine(OpenAiSimulation.url(OpenAiSimulation.SERVICE), model, Optional.empty(),
            EnabledSpaces.every(), timeout, 1);
   }
}
