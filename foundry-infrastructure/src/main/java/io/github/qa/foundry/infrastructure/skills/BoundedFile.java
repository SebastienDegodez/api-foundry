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
import java.util.Optional;
import java.util.Set;

/**
 * A team file read as untrusted (§11 Isolation): opened once without following
 * a symbolic link, only when it is a regular file, at most a given number of
 * bytes through a stream that stops one byte past, decoded as strict UTF-8.
 * Anything else reads as none, never an exception.
 */
final class BoundedFile {
   private BoundedFile() {
   }

   static Optional<String> text(Path file, int largest) {
      try {
         BasicFileAttributes attributes = Files.readAttributes(file, BasicFileAttributes.class,
               LinkOption.NOFOLLOW_LINKS);
         if (!attributes.isRegularFile() || attributes.size() > largest) {
            return Optional.empty();
         }
         try (InputStream input = Channels.newInputStream(
               Files.newByteChannel(file, Set.of(StandardOpenOption.READ, LinkOption.NOFOLLOW_LINKS)))) {
            byte[] bytes = input.readNBytes(largest + 1);
            return Optional.of(bytes).filter(read -> read.length <= largest).flatMap(BoundedFile::utf8);
         }
      } catch (IOException | RuntimeException unreadable) {
         return Optional.empty();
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
