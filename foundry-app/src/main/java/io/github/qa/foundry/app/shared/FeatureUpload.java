package io.github.qa.foundry.app.shared;

import io.github.qa.foundry.domain.design.FeatureDocument;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import org.jboss.resteasy.reactive.multipart.FileUpload;

/**
 * Turns an uploaded {@code .feature} file into a feature document; its file
 * name is its repository path ({@code features/pastry.feature}).
 */
public final class FeatureUpload {
   private FeatureUpload() {
   }

   public static FeatureDocument document(FileUpload upload) {
      try {
         return new FeatureDocument(upload.fileName(), Files.readString(upload.uploadedFile(), StandardCharsets.UTF_8));
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
