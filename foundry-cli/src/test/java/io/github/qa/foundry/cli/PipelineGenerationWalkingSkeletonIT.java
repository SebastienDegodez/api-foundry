package io.github.qa.foundry.cli;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import java.util.concurrent.TimeUnit;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * Walking skeleton of S1: Karim's pipeline runs the packaged CLI,
 * {@code java -jar foundry-cli.jar generate}, as a separate process, on the
 * reference Order API 1.0, from the folder of his team space: production
 * composition, real OpenAPI reader, generation, checks, coverage report and
 * archive written on disk.
 */
class PipelineGenerationWalkingSkeletonIT {
   private static final Path JAR = Path.of("target", "foundry-cli.jar").toAbsolutePath();

   @TempDir
   Path workspace;

   // Walking skeleton of S1_Karim obtient la génération et le rapport de
   // couverture par opération sans ouvrir l'IHM
   @Test
   void karimsPipelineRunsThePackagedCliAndGetsTheCoverageReport() throws IOException, InterruptedException {
      Path teamSpace = ReferenceDatasets.teamSpace(workspace);
      Path output = workspace.resolve("build");
      Path java = Path.of(System.getProperty("java.home"), "bin", "java");

      Process process = new ProcessBuilder(List.of(java.toString(), "-jar", JAR.toString(), "generate", "--contract",
            ReferenceDatasets.contract("order-api-1.0").toString(), "--out", "zip", "--output-directory",
            output.toString(), "--language", "fr")).directory(teamSpace.toFile()).redirectErrorStream(true).start();
      String printed = new String(process.getInputStream().readAllBytes(), StandardCharsets.UTF_8);
      assertTrue(process.waitFor(2, TimeUnit.MINUTES), printed);

      assertEquals(0, process.exitValue(), printed);
      assertTrue(printed.contains(ReferenceDatasets.SUMMARY_FR), printed);
      assertTrue(Files.isRegularFile(output.resolve("order-api-1.0-examples.zip")), printed);
   }
}
