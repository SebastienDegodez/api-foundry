package io.github.qa.foundry.infrastructure.ai;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.design.port.AiAnswer;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.AskedField;
import io.github.qa.foundry.application.design.port.EnabledEngine;
import io.github.qa.foundry.domain.shared.AiProvider;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import java.util.List;
import java.util.Optional;
import java.util.stream.IntStream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * Copilot CLI run as a subprocess (E4.5), proven on harmless scripted
 * executables of {@code src/test/resources/ai} in its place: no Copilot, no
 * network, no file written. Each script stands for one behaviour of the real
 * executable.
 */
class CopilotCliEngineTest {
   private static final Duration TIMEOUT = Duration.ofSeconds(10);
   private static final AskedField PRICE = new AskedField("POST /pastry", "request.body.price", "price",
         "{\"type\":\"number\",\"minimum\":0.50,\"multipleOf\":0.50}");
   private static final AskedField NAME = new AskedField("POST /pastry", "request.body.name", "name",
         "{\"type\":\"string\"}");

   @Test
   void answersEachGapByItsNumberWithTheModelThatAnswered() {
      Optional<AiAnswer> answer = engine("answers", TIMEOUT).fill(question(PRICE, NAME, PRICE, PRICE, PRICE));

      assertEquals(Optional.of(new AiAnswer("gpt-4.1", List.of(Optional.of("12.50"), Optional.of("\"Millefeuille\""),
            Optional.empty(), Optional.of("true"), Optional.empty()))), answer);
   }

   @Test
   void passesTheQuestionAsOneArgumentAmongAFixedListNeverThroughAShell(@TempDir Path folder) {
      Path marker = folder.resolve("injected");
      AskedField hostile = new AskedField("POST /pastry", "request.body.name", "\"; touch " + marker + "; echo \"",
            "$(touch " + marker + ") `touch " + marker + "`");

      Optional<AiAnswer> answer = engine("arguments", TIMEOUT).fill(question(hostile));

      assertEquals(Optional.of(List.of(Optional.of("5"))), answer.map(AiAnswer::values));
      assertFalse(Files.exists(marker), "a value of the question ran as a command");
   }

   @Test
   void runsWithOnlyAnswerOutputItsModelAndNeitherShellNorWriteTools() {
      Optional<AiAnswer> answer = engine("arguments", TIMEOUT).fill(question(PRICE, NAME));

      assertEquals(Optional.of("\"yes -s --model=gpt-4.1 --deny-tool=shell --deny-tool=write\""),
            answer.flatMap(answered -> answered.values().get(1)));
   }

   @Test
   void answersNothingWhenItDoesNotEndInTime() {
      long started = System.nanoTime();

      Optional<AiAnswer> answer = engine("slow", Duration.ofMillis(300)).fill(question(PRICE));

      assertEquals(Optional.empty(), answer);
      assertTrue(Duration.ofNanos(System.nanoTime() - started).compareTo(Duration.ofSeconds(5)) < 0,
            "the run was not cut at its timeout");
   }

   @Test
   void answersNothingWhenItsOutputGoesBeyondItsBound() {
      long started = System.nanoTime();

      Optional<AiAnswer> answer = engine("flood", TIMEOUT).fill(question(PRICE));

      assertEquals(Optional.empty(), answer);
      assertTrue(Duration.ofNanos(System.nanoTime() - started).compareTo(TIMEOUT) < 0,
            "the output was not cut at its bound");
   }

   @Test
   void answersNothingWhenItFails() {
      assertEquals(Optional.empty(), engine("fails", TIMEOUT).fill(question(PRICE)));
   }

   @Test
   void answersNothingWhenItCannotStart() {
      CopilotCliEngine missing = new CopilotCliEngine(script("missing"), "gpt-4.1", TIMEOUT);

      assertEquals(Optional.empty(), missing.fill(question(PRICE)));
   }

   @Test
   void runsARelativeExecutableFromTheCurrentFolderNotFromItsEmptyOne() {
      CopilotCliEngine relative = new CopilotCliEngine(Path.of("src", "test", "resources", "ai", "answers"), "gpt-4.1",
            TIMEOUT);

      assertEquals(Optional.of("12.50"), relative.fill(question(PRICE)).flatMap(answer -> answer.values().get(0)));
   }

   @Test
   void answersNothingWithoutAJsonObject() {
      assertEquals(Optional.empty(), engine("prose", TIMEOUT).fill(question(PRICE)));
   }

   @Test
   void answersOnlyForCopilotCli() {
      AiQuestion other = new AiQuestion(new AiProvider("openai"), List.of(PRICE));

      assertEquals(Optional.empty(), engine("answers", TIMEOUT).fill(other));
   }

   @Test
   void isEnabledWithItsModelOnlyWhenTheInstanceNamesItsExecutableAndAModel() {
      assertEquals(List.of(new EnabledEngine(new AiProvider("copilot-cli"), "gpt-4.1")),
            engine("answers", TIMEOUT).enabled());
      assertEquals(List.of(), new CopilotCliEngine(null, "gpt-4.1", TIMEOUT).enabled());
      assertEquals(List.of(), new CopilotCliEngine(script("answers"), null, TIMEOUT).enabled());
      assertEquals(List.of(), new CopilotCliEngine(script("answers"), "gpt 4; rm", TIMEOUT).enabled());
      assertEquals(Optional.empty(), new CopilotCliEngine(null, "gpt-4.1", TIMEOUT).fill(question(PRICE)));
   }

   @Test
   void thePromptListsEachGapByNumberWithinItsBound() {
      String prompt = CopilotCliEngine.prompt(List.of(PRICE, NAME));

      assertTrue(prompt.contains("1. POST /pastry request.body.price (price): " + PRICE.schema() + "\n"), prompt);
      assertTrue(prompt.contains("2. POST /pastry request.body.name (name): {\"type\":\"string\"}\n"), prompt);
      assertTrue(CopilotCliEngine.prompt(IntStream.range(0, 2000).mapToObj(index -> PRICE).toList())
            .length() <= CopilotCliEngine.LONGEST_PROMPT);
   }

   private static CopilotCliEngine engine(String script, Duration timeout) {
      return new CopilotCliEngine(script(script), "gpt-4.1", timeout);
   }

   private static Path script(String name) {
      return Path.of("src", "test", "resources", "ai", name).toAbsolutePath();
   }

   private static AiQuestion question(AskedField... fields) {
      return new AiQuestion(new AiProvider("copilot-cli"), List.of(fields));
   }
}
