package io.github.qa.foundry.app.shared;

import io.github.qa.foundry.domain.design.FeatureDocument;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.List;
import java.util.stream.IntStream;
import org.jboss.resteasy.reactive.multipart.FileUpload;

/**
 * Turns uploaded {@code .feature} files into feature documents named by their
 * repository path ({@code features/pastry.feature}): the path sent with the
 * file at the same rank, else the file name (a browser sends no directory).
 */
public final class FeatureUpload {
   private FeatureUpload() {
   }

   public static List<FeatureDocument> documents(List<FileUpload> uploads, List<String> paths) {
      return IntStream.range(0, uploads.size()).mapToObj(index -> document(uploads.get(index),
            index < paths.size() ? paths.get(index) : uploads.get(index).fileName())).toList();
   }

   private static FeatureDocument document(FileUpload upload, String path) {
      try {
         return new FeatureDocument(path, Files.readString(upload.uploadedFile(), StandardCharsets.UTF_8));
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
