package io.github.qa.foundry.infrastructure.filesystem;

import java.io.IOException;
import java.io.InputStream;
import java.nio.channels.Channels;
import java.nio.file.Files;
import java.nio.file.LinkOption;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.nio.file.attribute.BasicFileAttributes;
import java.time.Duration;
import java.util.Set;
import java.util.concurrent.ExecutionException;
import java.util.concurrent.FutureTask;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.TimeoutException;

/**
 * The bytes of a team file, opened once without following a symbolic link and
 * read through a stream that stops one byte past its bound, within a patience
 * (§11 Innocuité): a file swapped for a named pipe between its check and its
 * opening never holds the request. A reader blocked on a pipe past the patience
 * is released, the pipe opened once for reading and writing, which never
 * blocks, and closed at once, so that its opening returns and reads nothing; a
 * reader blocked on its read is freed by its interruption: no thread is left
 * behind.
 */
final class PatientReading {
   static final String READER = "team-file-reader";

   private PatientReading() {
   }

   static byte[] bytes(Path file, long largest, Duration patience) {
      FutureTask<byte[]> reading = new FutureTask<>(() -> read(file, largest));
      Thread.ofPlatform().daemon().name(READER).start(reading);
      try {
         return reading.get(patience.toMillis(), TimeUnit.MILLISECONDS);
      } catch (TimeoutException late) {
         reading.cancel(true);
         release(file);
         throw new IllegalStateException("file not read in time");
      } catch (ExecutionException failed) {
         throw new IllegalStateException("file not read", failed.getCause());
      } catch (InterruptedException interrupted) {
         Thread.currentThread().interrupt();
         reading.cancel(true);
         release(file);
         throw new IllegalStateException("file not read", interrupted);
      }
   }

   private static byte[] read(Path file, long largest) throws IOException {
      try (InputStream input = Channels
            .newInputStream(Files.newByteChannel(file, Set.of(StandardOpenOption.READ, LinkOption.NOFOLLOW_LINKS)))) {
         byte[] bytes = input.readNBytes((int) largest + 1);
         if (bytes.length > largest) {
            throw new IllegalStateException("file too large");
         }
         return bytes;
      }
   }

   /**
    * Opens a named pipe for reading and writing at once, which never blocks, and
    * closes it: a reader blocked on its opening goes. Only a pipe, as checked just
    * before (a file swapped in after the check is opened, never written nor cut),
    * nothing written.
    */
   private static void release(Path file) {
      try {
         if (Files.readAttributes(file, BasicFileAttributes.class, LinkOption.NOFOLLOW_LINKS).isOther()) {
            Files.newByteChannel(file,
                  Set.of(StandardOpenOption.READ, StandardOpenOption.WRITE, LinkOption.NOFOLLOW_LINKS)).close();
         }
      } catch (IOException | RuntimeException notReleased) {
         // The reader stays blocked until the pipe opens: nothing more to do.
      }
   }
}
