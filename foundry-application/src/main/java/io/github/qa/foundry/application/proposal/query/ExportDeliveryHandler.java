package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.ArchiveWriter;
import io.github.qa.foundry.domain.proposal.DeliveryBlocked;
import io.github.qa.foundry.domain.proposal.DeliveryContent;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.ProposedFiles;

/**
 * Handles {@link ExportDelivery} through the {@link DeliveryGate}: the files of
 * the proposal's candidate, without the examples of rejected items, and their
 * archive, once the checks of E1.10 found no failure in them; refused with
 * {@link DeliveryBlocked} while a check fails (P-I5), or
 * {@link ProposalNotFound}. Nothing is stored or frozen, no event is raised.
 */
public final class ExportDeliveryHandler {
   private final ProposalRepository proposals;
   private final DeliveryGate gate;
   private final ArchiveWriter archiveWriter;

   public ExportDeliveryHandler(ProposalRepository proposals, DeliveryGate gate, ArchiveWriter archiveWriter) {
      this.proposals = proposals;
      this.gate = gate;
      this.archiveWriter = archiveWriter;
   }

   public DeliveryExport handle(ExportDelivery query) {
      DeliveryContent content = gate.export(proposals.find(query.proposalId(), query.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(query.proposalId())), query.teamSpaceId());
      ProposedFiles files = content.files();
      return new DeliveryExport(content.archiveName(), files.stream().toList(), archiveWriter.pack(files));
   }
}
