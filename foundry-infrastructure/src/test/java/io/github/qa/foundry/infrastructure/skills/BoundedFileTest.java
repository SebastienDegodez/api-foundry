package io.github.qa.foundry.infrastructure.skills;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;
import static org.junit.jupiter.api.Assumptions.assumeTrue;

import java.io.IOException;
import java.io.OutputStream;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import java.util.Optional;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * A team file read as untrusted (§11 Isolation): what is opened is read within
 * a patience, so that a named pipe swapped in after the check never blocks a
 * generation.
 */
class BoundedFileTest {
   @TempDir
   Path folder;

   @Test
   void aRegularFileIsReadWithinThePatience() throws IOException {
      Path file = Files.writeString(folder.resolve("SKILL.md"), "Rules", StandardCharsets.UTF_8);

      assertEquals(Optional.of("Rules"), BoundedFile.opened(file, 64, Duration.ofSeconds(2)));
      assertEquals(Optional.empty(), BoundedFile.opened(file, 4, Duration.ofSeconds(2)));
   }

   @Test
   void aNamedPipeOpenedAfterTheCheckReadsAsNoneOnceThePatienceHasPassed() throws Exception {
      Path pipe = folder.resolve("SKILL.md");
      assumeTrue(madeAPipe(pipe), "mkfifo is not available");
      long started = System.nanoTime();

      Optional<String> text = BoundedFile.opened(pipe, 64, Duration.ofMillis(200));

      assertEquals(Optional.empty(), text);
      assertTrue(Duration.ofNanos(System.nanoTime() - started).compareTo(Duration.ofSeconds(2)) < 0);
      assertEquals(Optional.empty(), BoundedFile.text(pipe, 64));
      try (OutputStream release = Files.newOutputStream(pipe)) {
         release.flush();
      }
   }

   private static boolean madeAPipe(Path pipe) {
      try {
         return new ProcessBuilder("mkfifo", pipe.toString()).start().waitFor() == 0;
      } catch (IOException | InterruptedException unavailable) {
         return false;
      }
   }
}
