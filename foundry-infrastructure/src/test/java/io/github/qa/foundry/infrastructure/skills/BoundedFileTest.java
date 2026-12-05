package io.github.qa.foundry.infrastructure.skills;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;
import static org.junit.jupiter.api.Assumptions.assumeTrue;

import java.io.IOException;
import java.io.OutputStream;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.time.Duration;
import java.util.List;
import java.util.Optional;
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.TimeUnit;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.io.TempDir;

/**
 * A team file read as untrusted (§11 Isolation): what is opened is read within
 * a patience, so that a named pipe swapped in after the check never blocks a
 * generation.
 */
class BoundedFileTest {
   private static final Path MKFIFO = Path.of("/usr/bin/mkfifo");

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
   }

   @Test
   void pipesGivenUpReleaseTheirReadersSoThatTheNextReadingStillReads() throws Exception {
      Path first = folder.resolve("first.agent.md");
      Path second = folder.resolve("second.agent.md");
      assumeTrue(madeAPipe(first) && madeAPipe(second), "mkfifo is not available");
      Path file = Files.writeString(folder.resolve("SKILL.md"), "Rules", StandardCharsets.UTF_8);

      assertEquals(Optional.empty(), BoundedFile.opened(first, 64, Duration.ofMillis(100)));
      assertEquals(Optional.empty(), BoundedFile.opened(second, 64, Duration.ofMillis(100)));

      assertEquals(Optional.of("Rules"), BoundedFile.opened(file, 64, Duration.ofMillis(500)));
   }

   @Test
   void pipesWhoseWriterStaysOpenOrThatNoOneWritesNeverHoldTheReaders() throws Exception {
      Path first = folder.resolve("first.agent.md");
      Path second = folder.resolve("second.agent.md");
      Path third = folder.resolve("third.agent.md");
      assumeTrue(madeAPipe(first) && madeAPipe(second) && madeAPipe(third), "mkfifo is not available");
      Path file = Files.writeString(folder.resolve("SKILL.md"), "Rules", StandardCharsets.UTF_8);
      List<CompletableFuture<OutputStream>> writers = List.of(holdWriter(first), holdWriter(second));
      try {
         assertEquals(Optional.empty(), BoundedFile.opened(first, 64, Duration.ofMillis(100)));
         assertEquals(Optional.empty(), BoundedFile.opened(second, 64, Duration.ofMillis(100)));
         assertEquals(Optional.empty(), BoundedFile.opened(third, 64, Duration.ofMillis(100)));

         assertEquals(Optional.of("Rules"), BoundedFile.opened(file, 64, Duration.ofMillis(500)));
      } finally {
         for (CompletableFuture<OutputStream> writer : writers) {
            writer.get(2, TimeUnit.SECONDS).close();
         }
      }
   }

   /**
    * A writer that opens the pipe and keeps it open without writing, so that a
    * reader blocks on it whatever opens and closes it besides.
    */
   private static CompletableFuture<OutputStream> holdWriter(Path pipe) {
      CompletableFuture<OutputStream> writer = new CompletableFuture<>();
      Thread.ofPlatform().daemon().start(() -> {
         try {
            writer.complete(Files.newOutputStream(pipe));
         } catch (IOException unopened) {
            writer.completeExceptionally(new UncheckedIOException(unopened));
         }
      });
      return writer;
   }

   private static boolean madeAPipe(Path pipe) {
      assumeTrue(Files.isExecutable(MKFIFO), "mkfifo is not available");
      try {
         return new ProcessBuilder(MKFIFO.toString(), pipe.toString()).start().waitFor() == 0;
      } catch (IOException | InterruptedException unavailable) {
         return false;
      }
   }
}
