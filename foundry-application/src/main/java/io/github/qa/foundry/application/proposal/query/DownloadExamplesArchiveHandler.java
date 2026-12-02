package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.ArchiveWriter;
import io.github.qa.foundry.domain.proposal.ApprovedSnapshot;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.ProposedFiles;

/**
 * Handles {@link DownloadExamplesArchive}: packs the files of the approved
 * snapshot into one archive each time; refused before approval.
 */
public final class DownloadExamplesArchiveHandler {
   private final ProposalRepository proposals;
   private final ArchiveWriter archiveWriter;

   public DownloadExamplesArchiveHandler(ProposalRepository proposals, ArchiveWriter archiveWriter) {
      this.proposals = proposals;
      this.archiveWriter = archiveWriter;
   }

   public ExamplesArchive handle(DownloadExamplesArchive query) {
      ApprovedSnapshot snapshot = proposals.find(query.proposalId(), query.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(query.proposalId())).approvedSnapshot();
      ProposedFiles files = snapshot.files();
      return new ExamplesArchive(snapshot.archiveName(), files.paths(), archiveWriter.pack(files));
   }
}
