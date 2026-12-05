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
 * is released, the pipe opened once for writing and closed at once, so that its
 * opening returns and reads nothing: no reader thread is left behind.
 */
final class PatientReading {
   static final String READER = "team-file-reader";
   private static final Duration RELEASE = Duration.ofSeconds(1);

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
    * Opens a named pipe for writing and closes it, which lets the reader blocked
    * on its opening go; never a regular file, nothing written, within
    * {@link #RELEASE}.
    */
   private static void release(Path file) {
      try {
         if (!Files.readAttributes(file, BasicFileAttributes.class, LinkOption.NOFOLLOW_LINKS).isOther()) {
            return;
         }
         FutureTask<Void> opening = new FutureTask<>(() -> {
            Files.newByteChannel(file, Set.of(StandardOpenOption.WRITE, LinkOption.NOFOLLOW_LINKS)).close();
            return null;
         });
         Thread.ofPlatform().daemon().name(READER + "-release").start(opening);
         opening.get(RELEASE.toMillis(), TimeUnit.MILLISECONDS);
      } catch (IOException | ExecutionException | TimeoutException | RuntimeException notReleased) {
         // The reader stays blocked until the pipe opens: nothing more to do.
      } catch (InterruptedException interrupted) {
         Thread.currentThread().interrupt();
      }
   }
}
