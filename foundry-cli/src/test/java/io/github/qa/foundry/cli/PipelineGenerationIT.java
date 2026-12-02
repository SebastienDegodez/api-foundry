package io.github.qa.foundry.cli;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.io.IOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * AC-01 (#31, E1.6) on the real CLI and the reference Order API 1.0: the
 * generation runs without the web page, the coverage report per operation is
 * printed, the checks of E1.10 run and the examples file is written at its
 * repository path.
 */
class PipelineGenerationIT {
   @TempDir
   Path workspace;

   // S1_Karim obtient la génération et le rapport de couverture par opération
   // sans ouvrir l'IHM
   @Test
   void s1KarimGetsTheGenerationAndTheCoverageReportPerOperation() throws IOException {
      Path teamSpace = ReferenceDatasets.teamSpace(workspace);
      Path output = workspace.resolve("build");

      CliRun run = CliRun.of("generate", "--contract", ReferenceDatasets.contract("order-api-1.0").toString(),
            "--team-space", teamSpace.toString(), "--output-directory", output.toString(), "--language", "fr");

      assertEquals(0, run.exitCode(), run.errors() + run.output());
      List<String> lines = run.output().lines().map(String::strip).toList();
      assertTrue(lines.contains("GET /orders : nominal"), run.output());
      assertTrue(lines.contains("POST /orders : nominal, declared-error"), run.output());
      assertTrue(lines.contains("GET /orders/{id} : nominal, declared-error"), run.output());
      assertTrue(lines.contains("PUT /orders/{id} : nominal, declared-error"), run.output());
      assertTrue(lines.contains("DELETE /orders/{id} : nominal, declared-error"), run.output());
      assertTrue(lines.contains("POST /orders/{id}/cancel : nominal"), run.output());
      assertTrue(lines.contains(ReferenceDatasets.SUMMARY_FR), run.output());
      assertTrue(lines.contains("APIExamples valides contre v1alpha1 : réussi"), run.output());
      String examples = Files.readString(output.resolve("examples/order-api-1.0.examples.yaml"));
      assertTrue(examples.contains("kind: APIExamples"), examples);
   }
}
