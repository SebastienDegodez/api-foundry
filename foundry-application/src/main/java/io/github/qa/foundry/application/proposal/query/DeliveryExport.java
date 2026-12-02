package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ArchiveName;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import java.util.List;

/**
 * Read model of {@link ExportDelivery}: the archive's name, the checked files
 * at their repository paths and their archive. Holds its own copy of the
 * archive's bytes and hands out copies.
 */
public record DeliveryExport(ArchiveName archiveName, List<ProposedFile> files, byte[] archive) {
   public DeliveryExport {
      files = List.copyOf(files);
      archive = archive.clone();
   }

   /** A copy of the archive's bytes. */
   @Override
   public byte[] archive() {
      return archive.clone();
   }
}
