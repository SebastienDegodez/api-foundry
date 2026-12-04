package io.github.qa.foundry.application.feature.harimport;

import io.github.qa.foundry.application.traffic.port.RecordingReader;
import io.github.qa.foundry.domain.traffic.Recording;
import java.io.ByteArrayInputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.util.HashMap;
import java.util.Map;

/**
 * In-memory double of the HAR reader: answers the recording a scenario prepared
 * for a file. The HAR reader itself, its bounds and its refusals are proven by
 * the foundry-infrastructure tests on reference HAR files.
 */
final class InMemoryRecordings implements RecordingReader {
   private final Map<String, Recording> files = new HashMap<>();

   /** A file the reader reads as this recording. */
   InputStream file(String name, Recording recording) {
      files.put(name, recording);
      return new ByteArrayInputStream(name.getBytes(StandardCharsets.UTF_8));
   }

   @Override
   public Recording recording(InputStream file) {
      try {
         return files.get(new String(file.readAllBytes(), StandardCharsets.UTF_8));
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
