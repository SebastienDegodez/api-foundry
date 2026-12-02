package io.github.qa.foundry.cli;

import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertThrows;

import io.github.qa.foundry.application.proposal.query.DeliveryExport;
import io.github.qa.foundry.domain.proposal.ArchiveName;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.List;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * {@code --out files} writes nothing unless every path stays in the output
 * directory.
 */
class OutputFormatTest {
   @TempDir
   Path workspace;

   @Test
   void aPathLeavingTheOutputDirectoryStopsTheWriteBeforeAnyFile() {
      Path output = workspace.resolve("build");
      DeliveryExport export = new DeliveryExport(new ArchiveName("order-api-1.0-examples.zip"),
            List.of(new ProposedFile("examples/order-api-1.0.examples.yaml", "kind: APIExamples\n"),
                  new ProposedFile("../escaped.yaml", "kind: APIExamples\n")),
            new byte[0]);

      assertThrows(UncheckedIOException.class, () -> OutputFormat.FILES.write(export, output));

      assertFalse(Files.exists(output.resolve("examples/order-api-1.0.examples.yaml")), "no file is written");
      assertFalse(Files.exists(workspace.resolve("escaped.yaml")), "nothing leaves the output directory");
   }
}
