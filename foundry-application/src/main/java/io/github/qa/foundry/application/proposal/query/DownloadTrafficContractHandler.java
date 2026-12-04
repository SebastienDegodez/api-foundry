package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ConsolidatedContract;
import io.github.qa.foundry.application.proposal.port.PreviewedTrafficContracts;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;

/**
 * Handles {@link DownloadTrafficContract} (E2.4, E1.10): the file is the
 * document of the preview the person read, kept by its digest, whatever the
 * traffic received or forgotten since; a preview no longer kept (past its time,
 * pushed out by newer ones, never made, or another team space's) is refused
 * with {@link TrafficContractOutdated}. The document must have an operation
 * ({@link TrafficContractEmpty}) and pass the checks of E1.10, its whole text
 * read for secrets ({@code DeliveryBlocked}). Nothing is written.
 */
public final class DownloadTrafficContractHandler {
   private final PreviewedTrafficContracts previews;
   private final DeliveryChecks checks;

   public DownloadTrafficContractHandler(PreviewedTrafficContracts previews, DeliveryChecks checks) {
      this.previews = previews;
      this.checks = checks;
   }

   public TrafficContractFile handle(DownloadTrafficContract query) {
      ConsolidatedContract contract = previews.previewed(query.teamSpaceId(), query.previewed())
            .orElseThrow(() -> new TrafficContractOutdated(query.flow()));
      if (contract.empty()) {
         throw new TrafficContractEmpty(query.flow());
      }
      TrafficContractDelivery delivery = new TrafficContractDelivery(contract);
      delivery.candidate().checkedWholeWith(checks);
      return new TrafficContractFile(delivery.file(), contract.document());
   }
}
