package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ArchiveName;
import io.github.qa.foundry.domain.proposal.ProposedFile;
import java.util.List;

/**
 * Read model of {@link ExportDelivery}: the archive's name, the checked files
 * at their repository paths and their archive.
 */
public record DeliveryExport(ArchiveName archiveName, List<ProposedFile> files, byte[] archive) {
   public DeliveryExport {
      files = List.copyOf(files);
   }
}
