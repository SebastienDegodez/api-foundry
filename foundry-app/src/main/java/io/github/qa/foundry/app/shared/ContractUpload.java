package io.github.qa.foundry.app.shared;

import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.domain.design.ContractDocument;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.CharacterCodingException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import org.jboss.resteasy.reactive.multipart.FileUpload;

/** Turns an uploaded contract file into a contract document. */
public final class ContractUpload {
   private ContractUpload() {
   }

   /**
    * The uploaded contract; refused when the request carries no file, and as
    * unreadable ({@code ContractNotReadable}, 422) when it is not UTF-8 text.
    */
   public static ContractDocument document(FileUpload upload) {
      if (upload == null) {
         throw new ContractFileMissing();
      }
      try {
         return new ContractDocument(upload.fileName(),
               Files.readString(upload.uploadedFile(), StandardCharsets.UTF_8));
      } catch (CharacterCodingException notText) {
         throw new ContractNotReadable(notText);
      } catch (IOException unreadable) {
         throw new UncheckedIOException(unreadable);
      }
   }
}
