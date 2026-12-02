package io.github.qa.foundry.cli;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.Map;
import java.util.stream.Stream;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;
import org.junit.jupiter.params.ParameterizedTest;
import org.junit.jupiter.params.provider.Arguments;
import org.junit.jupiter.params.provider.MethodSource;

/**
 * The exit codes the pipeline generation decides besides the checks (DESIGN,
 * pipeline-generation README): 64 for a command line the CLI does not accept, a
 * source not supported among them ({@code git:}, until its connector), 1 for a
 * generation that cannot run; and the person's language for the report.
 */
class CommandLineTest {
   @TempDir
   Path workspace;

   static Stream<Arguments> usageErrors() {
      String contract = ReferenceDatasets.contract("order-api-1.0").toString();
      return Stream.of(Arguments.of("no command", new String[]{}, "Missing command"),
            Arguments.of("unknown option", new String[]{"generate", "--contract", contract, "--colour"}, "--colour"),
            Arguments.of("no contract", new String[]{"generate"}, "--contract"),
            Arguments.of("unknown output", new String[]{"generate", "--contract", contract, "--out", "tar"}, "tar"),
            Arguments.of("git source", new String[]{"generate", "--contract", "git:payments/order-api/openapi.yaml"},
                  "contract source not supported: git:"),
            Arguments.of("Microcks API without version", new String[]{"generate", "--contract", "microcks:Order API"},
                  "microcks:<API name>:<version>"),
            Arguments.of("unknown technique",
                  new String[]{"generate", "--contract", contract, "--technique", "pairwise"},
                  "unknown technique: pairwise"));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("usageErrors")
   void aCommandLineTheCliDoesNotAcceptEndsWithTheUsageCode(String usage, String[] arguments, String message)
         throws IOException {
      Path teamSpace = ReferenceDatasets.teamSpace(workspace);
      String[] inTeamSpace = Stream
            .concat(Stream.of(arguments),
                  arguments.length > 1 ? Stream.of("--team-space", teamSpace.toString()) : Stream.empty())
            .toArray(String[]::new);

      CliRun run = CliRun.of(inTeamSpace);

      assertEquals(64, run.exitCode(), run.errors());
      assertTrue(run.errors().contains(message), run.errors());
   }

   static Stream<Arguments> invalidAddresses() {
      return Stream.of(Arguments.of("review page", "--review-page-url", "not a url", "missing.yaml"),
            Arguments.of("review page without scheme", "--review-page-url", "foundry.example.com/review",
                  "missing.yaml"),
            Arguments.of("Microcks", "--microcks-url", "ftp://microcks:8080", "microcks:Order API:1.0"),
            Arguments.of("Microcks not a url", "--microcks-url", "http://", "microcks:Order API:1.0"));
   }

   // Checked before the contract is read and before Microcks is called: the
   // contract file does not exist and no Microcks runs.
   @ParameterizedTest(name = "{0}")
   @MethodSource("invalidAddresses")
   void anInvalidAddressIsAUsageErrorCheckedFirst(String which, String option, String address, String contract)
         throws IOException {
      Path teamSpace = ReferenceDatasets.teamSpace(workspace);

      CliRun run = CliRun.of("generate", "--contract", contract, "--team-space", teamSpace.toString(), option, address);

      assertEquals(64, run.exitCode(), run.errors());
      assertTrue(run.errors().contains(option), run.errors());
   }

   @Test
   void aTeamSpaceFolderNotNamedAfterATeamSpaceIsAUsageError() throws IOException {
      Path folder = Files.createDirectories(workspace.resolve("Order API"));

      CliRun run = CliRun.of("generate", "--contract", ReferenceDatasets.contract("order-api-1.0").toString(),
            "--team-space", folder.toString());

      assertEquals(64, run.exitCode(), run.errors());
      assertTrue(run.errors().contains("must be named after its team space"), run.errors());
   }

   static Stream<Arguments> impossibleGenerations() {
      return Stream.of(Arguments.of("missing contract file", "missing.yaml", Map.of(), "file not readable"),
            Arguments.of("Microcks not configured", "microcks:Order API:1.0", Map.of(), "Microcks unavailable"),
            Arguments.of("not OpenAPI 3.x",
                  ReferenceDatasets.RESOURCES.resolve("team-spaces/payments-team/.foundry/config.yaml").toString(),
                  Map.of(), "only REST contracts"));
   }

   @ParameterizedTest(name = "{0}")
   @MethodSource("impossibleGenerations")
   void aGenerationThatCannotRunEndsWithCodeOne(String why, String contract, Map<String, String> variables,
         String message) throws IOException {
      Path teamSpace = ReferenceDatasets.teamSpace(workspace);

      CliRun run = CliRun.in(variables, "generate", "--contract", contract, "--team-space", teamSpace.toString(),
            "--output-directory", workspace.resolve("build").toString());

      assertEquals(1, run.exitCode(), run.errors());
      assertTrue(run.errors().contains(message), run.errors());
      assertTrue(Files.notExists(workspace.resolve("build")), "nothing is written");
   }

   @Test
   void aTeamSpaceWithoutSeedCannotGenerate() throws IOException {
      Path teamSpace = Files.createDirectories(workspace.resolve("seedless-team"));

      CliRun run = CliRun.of("generate", "--contract", ReferenceDatasets.contract("order-api-1.0").toString(),
            "--team-space", teamSpace.toString());

      assertEquals(1, run.exitCode(), run.errors());
      assertTrue(run.errors().contains("seed missing"), run.errors());
   }

   @Test
   void theReportSpeaksTheLanguageOfLangAndEnglishOtherwise() throws IOException {
      Path teamSpace = ReferenceDatasets.teamSpace(workspace);
      String[] arguments = {"generate", "--contract", ReferenceDatasets.contract("order-api-1.0").toString(),
            "--team-space", teamSpace.toString(), "--output-directory", workspace.resolve("build").toString()};

      CliRun french = CliRun.in(Map.of("LANG", "fr_FR.UTF-8"), arguments);
      CliRun english = CliRun.of(arguments);

      assertTrue(french.output().contains(ReferenceDatasets.SUMMARY_FR), french.output());
      assertTrue(english.output().contains("6/6 operations with a nominal, 4/6 with an error"), english.output());
   }

   @Test
   void theZipHoldsTheExamplesAtTheirRepositoryPath() throws IOException {
      Path teamSpace = ReferenceDatasets.teamSpace(workspace);
      Path output = workspace.resolve("build");

      CliRun run = CliRun.of("generate", "--contract", ReferenceDatasets.contract("order-api-1.0").toString(),
            "--team-space", teamSpace.toString(), "--out", "zip", "--output-directory", output.toString());

      assertEquals(0, run.exitCode(), run.errors());
      try (var zip = new java.util.zip.ZipFile(output.resolve("order-api-1.0-examples.zip").toFile())) {
         assertTrue(zip.getEntry("examples/order-api-1.0.examples.yaml") != null);
      }
   }

   // A flag does not fail the pipeline: a login API's password is only
   // SecretSuspected
   @Test
   void aFlaggedCheckKeepsTheArtefactsValid() throws IOException {
      Path teamSpace = ReferenceDatasets.teamSpace(workspace);
      Path output = workspace.resolve("build");

      CliRun run = CliRun.of("generate", "--contract", ReferenceDatasets.contract("login-api-1.0").toString(),
            "--team-space", teamSpace.toString(), "--output-directory", output.toString());

      assertEquals(0, run.exitCode(), run.errors() + run.output());
      assertTrue(run.output().contains("No secret : flagged"), run.output());
      assertTrue(Files.isRegularFile(output.resolve("examples/login-api-1.0.examples.yaml")), run.output());
   }

   @Test
   void helpEndsWithZero() {
      CliRun run = CliRun.of("generate", "--help");

      assertEquals(0, run.exitCode(), run.errors());
      assertTrue(run.output().contains("--contract"), run.output());
   }
}
