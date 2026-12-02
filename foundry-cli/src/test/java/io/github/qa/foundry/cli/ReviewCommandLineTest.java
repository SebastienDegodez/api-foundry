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
 * The command line of {@code foundry review} (E5.4): every action of the Review
 * screen and of the preview is a command; a command line it does not accept
 * ends with 64 before anything is sent, a Foundry instance that does not answer
 * with 1. Its decisions against a running instance are proven by the journeys
 * of foundry-app.
 */
class ReviewCommandLineTest {
   private static final String NOWHERE = "http://127.0.0.1:9/";

   @Test
   void everyActionOfTheReviewScreenIsACommand() {
      CliRun run = CliRun.of("review", "--help");

      assertEquals(0, run.exitCode(), run.errors());
      for (String command : List.of("list", "accept", "correct", "reject", "approve", "download", "describe",
            "preview")) {
         assertTrue(run.output().contains("  " + command + " "), command + " in " + run.output());
      }
   }

   @Test
   void aRefusalIsInThePersonsLanguage() {
      CliRun run = CliRun.in(Map.of("LANG", "fr_FR.UTF-8"), "review", "list", "--proposal", "p-1");

      assertEquals(64, run.exitCode(), run.errors());
      assertTrue(run.errors().contains("l'adresse de Foundry manque"), run.errors());
   }

   static Stream<Arguments> usageErrors() {
      return Stream.of(Arguments.of("no command", new String[]{"review"}, "Missing command"),
            Arguments.of("no proposal", new String[]{"review", "accept", "--item", "1"}, "--proposal"),
            Arguments.of("no item", new String[]{"review", "accept", "--proposal", "p-1"}, "--item"),
            Arguments.of("no reason", new String[]{"review", "reject", "--proposal", "p-1", "--item", "1"}, "--reason"),
            Arguments.of("blank reason",
                  new String[]{"review", "reject", "--proposal", "p-1", "--item", "1", "--reason", " ", "--foundry-url",
                        NOWHERE},
                  "a rejection needs a reason"),
            Arguments.of("no value",
                  new String[]{"review", "correct", "--proposal", "p-1", "--item", "1", "--path", "request.body.price"},
                  "--value"),
            Arguments.of("no Foundry address", new String[]{"review", "list", "--proposal", "p-1"},
                  "the address of Foundry is missing: --foundry-url or FOUNDRY_URL"),
            Arguments.of("Foundry address not http",
                  new String[]{"review", "list", "--proposal", "p-1", "--foundry-url", "foundry.example.com"},
                  "--foundry-url needs an absolute http or https address"));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("usageErrors")
   void aCommandLineTheReviewDoesNotAcceptEndsWithTheUsageCode(String usage, String[] arguments, String message) {
      CliRun run = CliRun.of(arguments);

      assertEquals(64, run.exitCode(), run.errors());
      assertTrue(run.errors().contains(message), run.errors());
   }

   @Test
   void theTokenNeverTravelsOverPlainHttpOutsideTheLoopback() {
      CliRun run = CliRun.in(Map.of("FOUNDRY_TOKEN", "secret-token", "FOUNDRY_URL", "http://foundry.example.com/"),
            "review", "list", "--proposal", "p-1");

      assertEquals(64, run.exitCode(), run.errors());
      assertTrue(run.errors().contains("--foundry-url needs https to send your token"), run.errors());
      assertTrue(!run.errors().contains("secret-token"), run.errors());
   }

   @Test
   void aFoundryInstanceThatDoesNotAnswerEndsWithOne() {
      CliRun run = CliRun.in(Map.of("FOUNDRY_URL", NOWHERE), "review", "accept", "--proposal", "p-1", "--item", "1");

      assertEquals(1, run.exitCode(), run.errors());
      assertTrue(run.errors().contains("Foundry unreachable at http://127.0.0.1:9"), run.errors());
   }
}
