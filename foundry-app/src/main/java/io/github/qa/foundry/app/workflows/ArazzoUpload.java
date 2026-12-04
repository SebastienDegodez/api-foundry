package io.github.qa.foundry.app.workflows;

import io.github.qa.foundry.application.design.port.ArazzoNotReadable;
import io.github.qa.foundry.domain.design.ArazzoDocument;
import java.io.IOException;
import java.io.InputStream;
import java.nio.ByteBuffer;
import java.nio.charset.CharacterCodingException;
import java.nio.charset.CodingErrorAction;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.List;
import org.jboss.resteasy.reactive.multipart.FileUpload;

/**
 * Turns an uploaded Arazzo file into an Arazzo document (E3.8): at most
 * {@value #LARGEST} bytes, read through a stream that stops one byte past, and
 * strict UTF-8; refused with {@link ArazzoNotReadable} otherwise, and with
 * {@link ArazzoFileMissing} when the request carries no file. Never a server
 * error on what was sent.
 */
final class ArazzoUpload {
   static final int LARGEST = 1_048_576;
   private static final String UNNAMED = "workflow.arazzo.yaml";

   private ArazzoUpload() {
   }

   static ArazzoDocument document(FileUpload upload) {
      if (upload == null) {
         throw new ArazzoFileMissing();
      }
      String name = upload.fileName() == null || upload.fileName().isBlank() ? UNNAMED : upload.fileName();
      try (InputStream input = Files.newInputStream(upload.uploadedFile())) {
         byte[] bytes = input.readNBytes(LARGEST + 1);
         if (bytes.length > LARGEST) {
            throw new ArazzoNotReadable(name, List.of("larger than 1 MiB"));
         }
         return new ArazzoDocument(name, StandardCharsets.UTF_8.newDecoder().onMalformedInput(CodingErrorAction.REPORT)
               .onUnmappableCharacter(CodingErrorAction.REPORT).decode(ByteBuffer.wrap(bytes)).toString());
      } catch (CharacterCodingException notText) {
         throw new ArazzoNotReadable(name, List.of("not UTF-8 text"));
      } catch (IOException unreadable) {
         throw new ArazzoNotReadable(name, List.of("cannot be read"));
      }
   }
}
