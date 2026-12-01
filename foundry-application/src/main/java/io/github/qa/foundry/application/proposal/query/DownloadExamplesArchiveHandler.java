package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.ArchiveWriter;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link DownloadExamplesArchive}. Skeleton: behaviour comes with the
 * story's delivery.
 */
public final class DownloadExamplesArchiveHandler {
   private final ProposalRepository proposals;
   private final ArchiveWriter archiveWriter;

   public DownloadExamplesArchiveHandler(ProposalRepository proposals, ArchiveWriter archiveWriter) {
      this.proposals = proposals;
      this.archiveWriter = archiveWriter;
   }

   public ExamplesArchive handle(DownloadExamplesArchive query) {
      return null;
   }
}
