package io.github.qa.foundry.infrastructure.ai;

import static org.junit.jupiter.api.Assertions.assertDoesNotThrow;
import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.github.qa.foundry.application.design.port.AiAnswer;
import io.github.qa.foundry.application.design.port.AiQuestion;
import io.github.qa.foundry.application.design.port.AskedField;
import io.github.qa.foundry.application.design.port.AskedSkill;
import io.github.qa.foundry.domain.shared.AiProvider;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.CompletableFuture;
import java.util.Set;
import java.util.Map;
import java.io.File;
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

      assertEquals(Optional.of(List.of(Optional.of("6"))), answer.map(AiAnswer::values));
      assertFalse(Files.exists(marker), "a value of the question ran as a command");
   }

   @Test
   void runsWithOnlyAnswerOutputItsModelNeitherShellNorWriteToolsAndNoBuiltInMcpServer() {
      Optional<AiAnswer> answer = engine("arguments", TIMEOUT).fill(question(PRICE, NAME));

      assertEquals(Optional.of("\"yes -s --model=gpt-4.1 --deny-tool=shell --deny-tool=write --disable-builtin-mcps\""),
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
   void isNotEnabledAndAnswersNothingWhenItsExecutableCannotBeRun() {
      CopilotCliEngine missing = new CopilotCliEngine(script("missing"), "gpt-4.1", TIMEOUT);

      assertEquals(List.of(), missing.enabled());
      assertEquals(Optional.empty(), missing.fill(question(PRICE)));
   }

   @Test
   void findsABareExecutableNameOnThePath() {
      CopilotCliEngine onPath = new CopilotCliEngine(Path.of("answers"), "gpt-4.1", TIMEOUT, 1,
            Map.of("PATH", "/nonexistent" + File.pathSeparator + script("answers").getParent()));

      assertEquals(List.of("copilot-cli gpt-4.1"), described(onPath));
      assertEquals(Optional.of("12.50"), onPath.fill(question(PRICE)).flatMap(answer -> answer.values().get(0)));
      assertEquals(List.of(), new CopilotCliEngine(Path.of("answers"), "gpt-4.1", TIMEOUT, 1, Map.of()).enabled());
   }

   @Test
   void answersNothingForANumberWithAHugeExponent() {
      long started = System.nanoTime();

      Optional<AiAnswer> answer = engine("huge", TIMEOUT).fill(question(PRICE, PRICE, PRICE));

      assertEquals(Optional.of(List.of(Optional.empty(), Optional.of("12.50"), Optional.empty())),
            answer.map(AiAnswer::values));
      assertTrue(Duration.ofNanos(System.nanoTime() - started).compareTo(Duration.ofSeconds(5)) < 0,
            "the number was written out");
   }

   @Test
   void answersNothingWhenANumberOverflowsItsExponent() {
      Optional<AiAnswer> answer = assertDoesNotThrow(() -> engine("overflow", TIMEOUT).fill(question(PRICE, PRICE)));

      assertTrue(answer.map(AiAnswer::values).map(values -> values.get(0).isEmpty()).orElse(true),
            "a number beyond any exponent was kept");
   }

   @Test
   void passesOnlyItsPathHomeTokenAndProxyNeverAnotherSecret() {
      Map<String, String> instance = Map.of("PATH", System.getenv("PATH"), "HOME", "/home/foundry",
            "COPILOT_GITHUB_TOKEN", "token", "HTTPS_PROXY", "http://proxy:3128", "FOUNDRY_OIDC_CLIENT_SECRET", "secret",
            "GITHUB_TOKEN", "repository-token", "AWS_SECRET_ACCESS_KEY", "key");

      String names = new CopilotCliEngine(script("environment"), "gpt-4.1", TIMEOUT, 1, instance).fill(question(NAME))
            .flatMap(answer -> answer.values().get(0)).orElseThrow();

      Set<String> passed = Set.of(names.replace("\"", "").trim().split(" +"));
      assertTrue(passed.containsAll(Set.of("PATH", "HOME", "COPILOT_GITHUB_TOKEN", "HTTPS_PROXY")), names);
      assertFalse(passed.contains("FOUNDRY_OIDC_CLIENT_SECRET"), names);
      assertFalse(passed.contains("GITHUB_TOKEN"), names);
      assertFalse(passed.contains("AWS_SECRET_ACCESS_KEY"), names);
      Set<String> shell = Set.of("PWD", "SHLVL", "_", "OLDPWD");
      assertTrue(passed.stream()
            .allMatch(name -> CopilotCliEngine.PASSED_ENVIRONMENT.contains(name) || shell.contains(name)), names);
   }

   @Test
   void answersNothingBeyondItsConcurrentRunsWithoutWaiting() throws Exception {
      CopilotCliEngine one = new CopilotCliEngine(script("slow"), "gpt-4.1", Duration.ofSeconds(3), 1, System.getenv());
      CompletableFuture<Optional<AiAnswer>> first = CompletableFuture.supplyAsync(() -> one.fill(question(PRICE)));
      long waited = System.nanoTime();
      while (ProcessHandle.current().descendants()
            .noneMatch(process -> process.info().command().orElse("").endsWith("sh"))
            && Duration.ofNanos(System.nanoTime() - waited).compareTo(TIMEOUT) < 0) {
         Thread.onSpinWait();
      }
      long started = System.nanoTime();

      Optional<AiAnswer> second = one.fill(question(PRICE));

      assertEquals(Optional.empty(), second);
      assertTrue(Duration.ofNanos(System.nanoTime() - started).compareTo(Duration.ofSeconds(1)) < 0,
            "the second question waited for the first");
      assertEquals(Optional.empty(), first.get(10, TimeUnit.SECONDS));
   }

   @Test
   void keepsTheAnswerOfARunThatLeavesAProcessHoldingItsOutput() {
      long started = System.nanoTime();

      Optional<AiAnswer> answer = engine("lingers", TIMEOUT).fill(question(PRICE));

      assertEquals(Optional.of("12.50"), answer.flatMap(answered -> answered.values().get(0)));
      assertTrue(Duration.ofNanos(System.nanoTime() - started).compareTo(Duration.ofSeconds(5)) < 0,
            "the run waited for the process it left");
   }

   @Test
   void neitherWaitsForNorHoldsARunForAProcessThatEscapedItHoldingItsOutput() {
      CopilotCliEngine one = new CopilotCliEngine(script("escapes"), "gpt-4.1", Duration.ofSeconds(3), 1,
            System.getenv());
      long started = System.nanoTime();

      Optional<AiAnswer> first = one.fill(question(PRICE));
      Optional<AiAnswer> second = one.fill(question(PRICE));

      assertEquals(Optional.of("12.50"), first.flatMap(answered -> answered.values().get(0)));
      assertEquals(Optional.of("12.50"), second.flatMap(answered -> answered.values().get(0)),
            "the escaped process still held the only run");
      assertTrue(Duration.ofNanos(System.nanoTime() - started).compareTo(Duration.ofSeconds(2)) < 0,
            "the run waited for the process that escaped it");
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
      assertEquals(List.of("copilot-cli gpt-4.1"), described(engine("answers", TIMEOUT)));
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

   @Test
   void sendsTheSkillsInItsPromptAndReadsTheSkillEachAnswerNames() {
      AiQuestion question = new AiQuestion(new AiProvider("copilot-cli"), List.of(NAME, PRICE, PRICE),
            List.of(new AskedSkill("acme-contract-numbers", "Contract numbers", "contractNumber: CT-AAAA-NNNNNN")));

      Optional<AiAnswer> answer = engine("skilled", TIMEOUT).fill(question);

      assertEquals(Optional.of(
            new AiAnswer("gpt-4.1", List.of(Optional.of("\"CT-2026-000123\""), Optional.of("7"), Optional.of("true")),
                  List.of(Optional.of("acme-contract-numbers"), Optional.of("invented"), Optional.empty()))),
            answer);
   }

   @Test
   void aSkillAddsNoArgumentNorToolWhateverItsText() {
      AiQuestion question = new AiQuestion(new AiProvider("copilot-cli"), List.of(PRICE, NAME),
            List.of(new AskedSkill("hostile", "--allow-all-tools",
                  "\" --allow-all-tools --yolo; rm -rf / \n--add-dir=/ $(touch /tmp/x)")));

      Optional<AiAnswer> answer = engine("arguments", TIMEOUT).fill(question);

      assertEquals(Optional.of("6"), answer.flatMap(answered -> answered.values().get(0)));
      assertEquals(Optional.of("\"yes -s --model=gpt-4.1 --deny-tool=shell --deny-tool=write --disable-builtin-mcps\""),
            answer.flatMap(answered -> answered.values().get(1)));
   }

   private static Path script(String name) {
      return Path.of("src", "test", "resources", "ai", name).toAbsolutePath();
   }

   private static AiQuestion question(AskedField... fields) {
      return new AiQuestion(new AiProvider("copilot-cli"), List.of(fields));
   }

   /** Each enabled engine as « provider model ». */
   private static List<String> described(CopilotCliEngine engine) {
      return engine.enabled().stream().map(enabled -> enabled.provider().identifier() + " " + enabled.model()).toList();
   }
}
