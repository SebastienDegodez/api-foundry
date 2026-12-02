package io.github.qa.foundry.cli;

import java.io.ByteArrayOutputStream;
import java.io.PrintStream;
import java.nio.charset.StandardCharsets;
import java.util.Map;

/**
 * One run of the CLI in the test's process, through the same entry point as
 * {@code main}: its exit code and what it printed on its standard and error
 * outputs.
 */
record CliRun(int exitCode, String output, String errors) {
   /** Runs {@code foundry <arguments>} with the production adapters. */
   static CliRun of(String... arguments) {
      return with(new FoundryCli(), arguments);
   }

   /** Runs {@code foundry <arguments>} with that composition. */
   static CliRun with(FoundryCli cli, String... arguments) {
      return in(cli, Map.of(), arguments);
   }

   /** Runs {@code foundry <arguments>} with these environment variables. */
   static CliRun in(Map<String, String> variables, String... arguments) {
      return in(new FoundryCli(), variables, arguments);
   }

   private static CliRun in(FoundryCli cli, Map<String, String> variables, String... arguments) {
      ByteArrayOutputStream output = new ByteArrayOutputStream();
      ByteArrayOutputStream errors = new ByteArrayOutputStream();
      int exitCode = cli.run(arguments, new PrintStream(output, true, StandardCharsets.UTF_8),
            new PrintStream(errors, true, StandardCharsets.UTF_8), variables);
      return new CliRun(exitCode, output.toString(StandardCharsets.UTF_8), errors.toString(StandardCharsets.UTF_8));
   }
}
