package io.github.qa.foundry.app.shared;

import io.github.qa.foundry.domain.design.ContractDocument;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import org.jboss.resteasy.reactive.multipart.FileUpload;

/** Turns an uploaded contract file into a contract document. */
public final class ContractUpload {
   private ContractUpload() {
   }

   public static ContractDocument document(FileUpload upload) {
      try {
         return new ContractDocument(upload.fileName(),
               Files.readString(upload.uploadedFile(), StandardCharsets.UTF_8));
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
