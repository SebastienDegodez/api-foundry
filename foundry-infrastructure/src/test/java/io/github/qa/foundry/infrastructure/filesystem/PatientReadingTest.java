package io.github.qa.foundry.infrastructure.filesystem;

import static org.junit.jupiter.api.Assertions.assertArrayEquals;
import static org.junit.jupiter.api.Assertions.assertThrows;
import static org.junit.jupiter.api.Assertions.assertTrue;
import static org.junit.jupiter.api.Assumptions.assumeTrue;

import java.io.IOException;
import java.io.OutputStream;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import java.time.Instant;
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.TimeUnit;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/** A team file read within a patience, its reader never left blocked (§11). */
class PatientReadingTest {
   @TempDir
   Path directory;

   @Test
   void readsARegularFileWithinItsBound() throws Exception {
      Path file = Files.writeString(directory.resolve("transitions.yaml"), "transitions: []\n");

      assertArrayEquals("transitions: []\n".getBytes(StandardCharsets.UTF_8),
            PatientReading.bytes(file, 1_000, Duration.ofSeconds(2)));
      assertThrows(IllegalStateException.class, () -> PatientReading.bytes(file, 4, Duration.ofSeconds(2)));
   }

   @Test
   void aNamedPipeOpenedPastThePatienceIsGivenUpAndItsReaderReleased() throws Exception {
      Path mkfifo = Path.of("/usr/bin/mkfifo");
      assumeTrue(Files.isExecutable(mkfifo), "mkfifo is available");
      Path pipe = directory.resolve("transitions.yaml");
      assumeTrue(new ProcessBuilder(mkfifo.toString(), pipe.toString()).start().waitFor() == 0, "mkfifo works");

      Instant started = Instant.now();
      assertThrows(IllegalStateException.class, () -> PatientReading.bytes(pipe, 1_000, Duration.ofMillis(200)));

      assertTrue(Duration.between(started, Instant.now()).compareTo(Duration.ofSeconds(2)) < 0, "given up in time");
      assertTrue(readersEnd(Duration.ofSeconds(3)), "no reader left blocked on the pipe");
   }

   @Test
   void aNamedPipeWhoseWriterStaysOpenIsGivenUpAndLeavesNoThread() throws Exception {
      Path mkfifo = Path.of("/usr/bin/mkfifo");
      assumeTrue(Files.isExecutable(mkfifo), "mkfifo is available");
      Path pipe = directory.resolve("transitions.yaml");
      assumeTrue(new ProcessBuilder(mkfifo.toString(), pipe.toString()).start().waitFor() == 0, "mkfifo works");
      CompletableFuture<OutputStream> writer = new CompletableFuture<>();
      Thread.ofPlatform().daemon().start(() -> {
         try {
            writer.complete(Files.newOutputStream(pipe));
         } catch (IOException unopened) {
            writer.completeExceptionally(unopened);
         }
      });
      try {
         assertThrows(IllegalStateException.class, () -> PatientReading.bytes(pipe, 1_000, Duration.ofMillis(200)));

         assertTrue(readersEnd(Duration.ofSeconds(3)), "a reader or a releaser left blocked on the pipe");
      } finally {
         writer.get(2, TimeUnit.SECONDS).close();
      }
   }

   private static boolean readersEnd(Duration patience) throws InterruptedException {
      Instant until = Instant.now().plus(patience);
      while (Instant.now().isBefore(until)) {
         if (Thread.getAllStackTraces().keySet().stream()
               .noneMatch(thread -> thread.getName().startsWith(PatientReading.READER) && thread.isAlive())) {
            return true;
         }
         Thread.sleep(20);
      }
      return false;
   }
}
