package io.github.qa.foundry.cli;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.List;
import java.util.Map;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * The command lines of the actions of the screens beyond the review (E5.4):
 * traffic and HAR, divergences, Arazzo workflows, the correction of an audit
 * and the pull request. A command line they do not accept ends with 64 before
 * anything is sent, a Foundry instance that does not answer with 1, in the
 * person's language. Their results against a running instance are proven by the
 * journeys of foundry-app.
 */
class ScreenCommandLineTest {
   private static final String NOWHERE = "http://127.0.0.1:9/";

   @Test
   void everyActionOfTheScreensIsACommand() {
      CliRun run = CliRun.of("--help");

      assertEquals(0, run.exitCode(), run.errors());
      for (String command : List.of("generate", "review", "audit", "traffic", "divergences", "workflows", "correction",
            "pr")) {
         assertTrue(run.output().contains("  " + command + " "), command + " in " + run.output());
      }
   }

   static Stream<Arguments> usageErrors() {
      return Stream.of(Arguments.of("no HAR", new String[]{"traffic"}, "--har"),
            Arguments.of("API without version",
                  new String[]{"divergences", "--api", "Claims API", "--foundry-url", NOWHERE},
                  "--api is written <name>:<version>, not: Claims API"),
            Arguments.of("API with an empty version",
                  new String[]{"divergences", "--api", "Claims API:", "--foundry-url", NOWHERE}, "--api is written"),
            Arguments.of("workflows without contract", new String[]{"workflows", "--from-traffic"}, "--contract"),
            Arguments.of("workflows of nothing",
                  new String[]{"workflows", "--contract", "openapi.yaml", "--foundry-url", NOWHERE},
                  "choose one: --from-traffic or --arazzo <file>"),
            Arguments.of("workflows of both",
                  new String[]{"workflows", "--contract", "openapi.yaml", "--from-traffic", "--arazzo", "a.yaml",
                        "--foundry-url", NOWHERE},
                  "choose one: --from-traffic or --arazzo <file>"),
            Arguments.of("correction without contract", new String[]{"correction"}, "--contract"),
            Arguments.of("pull request without repository", new String[]{"pr", "--proposal", "p-1"}, "--repository"),
            Arguments.of("no Foundry address", new String[]{"divergences"},
                  "the address of Foundry is missing: --foundry-url or FOUNDRY_URL"));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("usageErrors")
   void aCommandLineTheScreensDoNotAcceptEndsWithTheUsageCode(String usage, String[] arguments, String message) {
      CliRun run = CliRun.of(arguments);

      assertEquals(64, run.exitCode(), run.errors());
      assertTrue(run.errors().contains(message), run.errors());
   }

   @Test
   void aRefusalIsInFrenchWithLangFr() {
      CliRun run = CliRun.of("workflows", "--contract", "openapi.yaml", "--lang", "fr", "--foundry-url", NOWHERE);

      assertEquals(64, run.exitCode(), run.errors());
      assertTrue(run.errors().contains("choisissez l'un : --from-traffic ou --arazzo <fichier>"), run.errors());
   }

   static Stream<Arguments> commands() {
      return Stream.of(Arguments.of((Object) new String[]{"divergences"}),
            Arguments.of((Object) new String[]{"correction", "--contract", "git:openapi.yaml"}),
            Arguments.of((Object) new String[]{"pr", "--proposal", "p-1", "--repository", "payments/order-api"}));
   }

   @ParameterizedTest
   @MethodSource("commands")
   void aFoundryInstanceThatDoesNotAnswerEndsWithOneInThePersonsLanguage(String[] arguments) {
      CliRun run = CliRun.in(Map.of("FOUNDRY_URL", NOWHERE, "LANG", "fr_FR.UTF-8"), arguments);

      assertEquals(1, run.exitCode(), run.errors());
      assertTrue(run.errors().contains("Foundry injoignable à http://127.0.0.1:9"), run.errors());
   }

   @Test
   void aHarFileThatCannotBeReadEndsWithOne() {
      CliRun run = CliRun.of("traffic", "--har", "absent-capture.har", "--foundry-url", NOWHERE);

      assertEquals(1, run.exitCode(), run.errors());
      assertTrue(run.errors().contains("absent-capture.har"), run.errors());
   }
}
