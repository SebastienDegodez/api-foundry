package io.github.qa.foundry.infrastructure.archive;

import io.github.qa.foundry.application.proposal.port.ArchiveWriter;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import io.github.qa.foundry.domain.proposal.ProposedFiles;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.time.LocalDateTime;
import java.util.zip.ZipEntry;
import java.util.zip.ZipOutputStream;

/**
 * Packs files into a ZIP archive, entries in the given order with a fixed
 * timestamp, so the same files give the same bytes.
 */
public final class ZipArchiveWriter implements ArchiveWriter {
   private static final LocalDateTime ENTRY_TIME = LocalDateTime.of(1980, 1, 1, 0, 0);

   @Override
   public byte[] pack(ProposedFiles files) {
      ByteArrayOutputStream archive = new ByteArrayOutputStream();
      try (ZipOutputStream zip = new ZipOutputStream(archive, StandardCharsets.UTF_8)) {
         for (ProposedFile file : files.stream().toList()) {
            ZipEntry entry = new ZipEntry(file.path());
            entry.setTimeLocal(ENTRY_TIME);
            zip.putNextEntry(entry);
            zip.write(file.content().getBytes(StandardCharsets.UTF_8));
            zip.closeEntry();
         }
      } catch (IOException unwritable) {
         throw new UncheckedIOException(unwritable);
      }
      return archive.toByteArray();
   }
}
