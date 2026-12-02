package io.github.qa.foundry.app.shared;

import io.github.qa.foundry.domain.design.FeatureDocument;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.List;
import java.util.Optional;
import java.util.stream.IntStream;
import java.util.stream.Stream;
import org.jboss.resteasy.reactive.multipart.FileUpload;

/**
 * Turns uploaded {@code .feature} files into feature documents named by their
 * repository path ({@code features/pastry.feature}): the path sent with the
 * file at the same rank, else the file name (a browser sends no directory),
 * else {@code feature-<rank>}. An empty file holds no scenario and is left out.
 */
public final class FeatureUpload {
   private FeatureUpload() {
   }

   public static List<FeatureDocument> documents(List<FileUpload> uploads, List<String> paths) {
      List<FileUpload> files = uploads == null ? List.of() : uploads;
      List<String> named = paths == null ? List.of() : paths;
      return IntStream.range(0, files.size())
            .mapToObj(index -> document(files.get(index), path(files.get(index), named, index)).stream())
            .flatMap(document -> document).toList();
   }

   private static String path(FileUpload upload, List<String> paths, int index) {
      return Stream.of(index < paths.size() ? paths.get(index) : null, upload.fileName())
            .filter(path -> path != null && !path.isBlank()).findFirst().orElse("feature-" + (index + 1));
   }

   private static Optional<FeatureDocument> document(FileUpload upload, String path) {
      try {
         String content = Files.readString(upload.uploadedFile(), StandardCharsets.UTF_8);
         return content.isBlank() ? Optional.empty() : Optional.of(new FeatureDocument(path, content));
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
