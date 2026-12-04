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
import java.util.concurrent.ExecutionException;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import java.util.concurrent.Future;
import java.util.concurrent.TimeUnit;
import java.util.concurrent.TimeoutException;

/**
 * A team file read as untrusted (§11 Isolation): opened once without following
 * a symbolic link, only when it is a regular file, at most a given number of
 * bytes through a stream that stops one byte past, decoded as strict UTF-8,
 * within {@link #PATIENCE}: a file swapped for a named pipe between its check
 * and its opening, which would block the reading, reads as none once it has
 * passed. Anything else reads as none, never an exception.
 */
final class BoundedFile {
   static final Duration PATIENCE = Duration.ofSeconds(2);
   private static final ExecutorService READERS = Executors.newVirtualThreadPerTaskExecutor();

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
      Future<Optional<String>> reading = READERS.submit(() -> read(file, largest));
      try {
         return reading.get(patience.toMillis(), TimeUnit.MILLISECONDS);
      } catch (InterruptedException interrupted) {
         Thread.currentThread().interrupt();
         reading.cancel(true);
         return Optional.empty();
      } catch (ExecutionException | TimeoutException | RuntimeException unread) {
         reading.cancel(true);
         return Optional.empty();
      }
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
