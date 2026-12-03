package io.github.qa.foundry.cli;

import static org.junit.jupiter.api.Assertions.assertEquals;

import java.nio.file.Path;
import org.junit.jupiter.api.Test;

/**
 * The artifact of the SARIF report the CLI writes (E1.19): relative to the
 * working directory with forward slashes, a {@code file:} URI outside it.
 */
class ArtifactLocationTest {
   private static final Path WORKSPACE = Path.of("/builds/payments/order-api");

   @Test
   void aRelativePathStaysRelativeWithForwardSlashes() {
      assertEquals("contracts/order-api.yaml", ArtifactLocation.of("contracts\\order-api.yaml", WORKSPACE));
      assertEquals("contracts/order-api.yaml", ArtifactLocation.of("./contracts/order-api.yaml", WORKSPACE));
   }

   @Test
   void anAbsolutePathUnderTheWorkingDirectoryBecomesRelative() {
      assertEquals("contracts/order-api.yaml",
            ArtifactLocation.of("/builds/payments/order-api/contracts/order-api.yaml", WORKSPACE));
   }

   @Test
   void anAbsolutePathOutsideTheWorkingDirectoryIsAFileUri() {
      assertEquals("file:///tmp/order%20api.yaml", ArtifactLocation.of("/tmp/order api.yaml", WORKSPACE));
      assertEquals("file:///builds/shared/order-api.yaml",
            ArtifactLocation.of("../../shared/order-api.yaml", WORKSPACE));
   }

   @Test
   void aWindowsPathWithADriveIsAFileUri() {
      assertEquals("file:///C:/work/order%20api.yaml", ArtifactLocation.of("C:\\work\\order api.yaml", WORKSPACE));
   }
}
