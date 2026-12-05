package io.github.qa.foundry.infrastructure.skills;

import java.io.IOException;
import java.io.InputStream;
import java.nio.ByteBuffer;
import java.nio.channels.Channels;
import java.nio.charset.CharacterCodingException;
import java.nio.charset.CodingErrorAction;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.LinkOption;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.nio.file.attribute.BasicFileAttributes;
import java.time.Duration;
import java.util.Optional;
import java.util.Set;
import java.util.concurrent.ArrayBlockingQueue;
import java.util.concurrent.CompletableFuture;
import java.util.concurrent.ExecutionException;
import java.util.concurrent.Future;
import java.util.concurrent.FutureTask;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.ThreadPoolExecutor;
import java.util.concurrent.TimeoutException;

/**
 * A team file read as untrusted (§11 Isolation): opened once without following
 * a symbolic link, only when it is a regular file, at most a given number of
 * bytes through a stream that stops one byte past, decoded as strict UTF-8,
 * within {@link #PATIENCE}: a file swapped for a named pipe between its check
 * and its opening, which would block the reading, reads as none once it has
 * passed, and its reader is released (the pipe opened once for writing and
 * closed at once, within {@link #RELEASE}), so that pipes never hold the
 * readers. Anything else reads as none, never an exception.
 */
final class BoundedFile {
   static final Duration PATIENCE = Duration.ofSeconds(2);
   private static final Duration RELEASE = Duration.ofSeconds(1);
   private static final int READERS_COUNT = 2;
   private static final int WAITING = 64;
   /**
    * A few readers, so that pipes that cannot be released never pile up threads:
    * once they are all blocked and their queue full, a reading reads as none.
    */
   private static final ThreadPoolExecutor READERS = new ThreadPoolExecutor(READERS_COUNT, READERS_COUNT, 0L,
         TimeUnit.MILLISECONDS, new ArrayBlockingQueue<>(WAITING),
         Thread.ofPlatform().daemon().name("skill-reader-", 0).factory(), new ThreadPoolExecutor.AbortPolicy());

   private BoundedFile() {
   }

   static Optional<String> text(Path file, int largest) {
      try {
         BasicFileAttributes attributes = Files.readAttributes(file, BasicFileAttributes.class,
               LinkOption.NOFOLLOW_LINKS);
         if (!attributes.isRegularFile() || attributes.size() > largest) {
            return Optional.empty();
         }
         return opened(file, largest, PATIENCE);
      } catch (IOException | RuntimeException unreadable) {
         return Optional.empty();
      }
   }

   /**
    * The file's text when it is opened and read within this patience; none
    * otherwise, the reading given up.
    */
   static Optional<String> opened(Path file, int largest, Duration patience) {
      Future<Optional<String>> reading = CompletableFuture.completedFuture(Optional.empty());
      try {
         reading = READERS.submit(() -> read(file, largest));
         return reading.get(patience.toMillis(), TimeUnit.MILLISECONDS);
      } catch (InterruptedException interrupted) {
         Thread.currentThread().interrupt();
         giveUp(reading);
         return Optional.empty();
      } catch (TimeoutException late) {
         giveUp(reading);
         release(file);
         return Optional.empty();
      } catch (ExecutionException | RuntimeException unread) {
         giveUp(reading);
         return Optional.empty();
      }
   }

   /**
    * Opens a named pipe for writing and closes it, which lets a reader blocked on
    * its opening go; never a regular file, nothing written, within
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
         Thread.ofPlatform().daemon().name("skill-reader-release").start(opening);
         opening.get(RELEASE.toMillis(), TimeUnit.MILLISECONDS);
      } catch (IOException | ExecutionException | TimeoutException | RuntimeException notReleased) {
         // The reader stays blocked until the pipe opens: the bounded readers hold.
      } catch (InterruptedException interrupted) {
         Thread.currentThread().interrupt();
      }
   }

   /** A reading given up leaves no cancelled task queued behind stuck readers. */
   private static void giveUp(Future<Optional<String>> reading) {
      reading.cancel(true);
      READERS.purge();
   }

   private static Optional<String> read(Path file, int largest) throws IOException {
      try (InputStream input = Channels
            .newInputStream(Files.newByteChannel(file, Set.of(StandardOpenOption.READ, LinkOption.NOFOLLOW_LINKS)))) {
         byte[] bytes = input.readNBytes(largest + 1);
         return Optional.of(bytes).filter(read -> read.length <= largest).flatMap(BoundedFile::utf8);
      }
   }

   private static Optional<String> utf8(byte[] bytes) {
      try {
         return Optional.of(StandardCharsets.UTF_8.newDecoder().onMalformedInput(CodingErrorAction.REPORT)
               .onUnmappableCharacter(CodingErrorAction.REPORT).decode(ByteBuffer.wrap(bytes)).toString());
      } catch (CharacterCodingException notUtf8) {
         return Optional.empty();
      }
   }
}
