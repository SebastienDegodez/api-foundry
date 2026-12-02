package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.port.ArchiveWriter;
import io.github.qa.foundry.domain.proposal.ArchiveName;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import java.util.List;

/**
 * Handles {@link ExportDelivery} through the {@link DeliveryGate}; nothing is
 * stored or frozen, no event is raised.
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
      return new DeliveryExport(new ArchiveName(""), List.of(), new byte[0]);
   }
}
