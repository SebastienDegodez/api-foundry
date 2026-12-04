package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ConsolidateTrafficContract;
import io.github.qa.foundry.application.design.api.ConsolidateTrafficContractHandler;
import io.github.qa.foundry.application.design.api.ConsolidatedContract;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.application.proposal.port.PreviewedTrafficContracts;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;

/**
 * Handles {@link PreviewTrafficContract} (E2.4, E1.10): the consolidation of
 * the flow by Test design, its file name, the SHA-256 of its document and the
 * verdict of the checks of E1.10 on it, as before any delivery, its whole
 * document read for secrets. The preview is kept a short while by its digest
 * ({@link PreviewedTrafficContracts}), so that the download gives that very
 * document; nothing else is written.
 */
public final class PreviewTrafficContractHandler {
   private final ConsolidateTrafficContractHandler consolidate;
   private final DeliveryChecks checks;
   private final PreviewedTrafficContracts previews;

   public PreviewTrafficContractHandler(ConsolidateTrafficContractHandler consolidate, DeliveryChecks checks,
         PreviewedTrafficContracts previews) {
      this.consolidate = consolidate;
      this.checks = checks;
      this.previews = previews;
   }

   public TrafficContractPreview handle(PreviewTrafficContract query) {
      ConsolidatedContract contract = consolidate
            .handle(new ConsolidateTrafficContract(query.teamSpaceId(), query.flow()));
      TrafficContractDelivery delivery = new TrafficContractDelivery(contract);
      String digest = ContractCorrections.digest(contract.document());
      previews.keep(query.teamSpaceId(), digest, contract);
      return new TrafficContractPreview(contract, delivery.file(), digest,
            DeliveryVerdict.of(checks.check(delivery.candidate()).readingItsContract()));
   }
}
