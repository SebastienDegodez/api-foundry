package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ConsolidateTrafficContract;
import io.github.qa.foundry.application.design.api.ConsolidateTrafficContractHandler;
import io.github.qa.foundry.application.design.api.ConsolidatedContract;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;

/**
 * Handles {@link PreviewTrafficContract} (E2.4, E1.10): the consolidation of
 * the flow by Test design, its file name, the SHA-256 of its document and the
 * verdict of the checks of E1.10 on it, as before any delivery. Nothing is
 * written.
 */
public final class PreviewTrafficContractHandler {
   private final ConsolidateTrafficContractHandler consolidate;
   private final DeliveryChecks checks;

   public PreviewTrafficContractHandler(ConsolidateTrafficContractHandler consolidate, DeliveryChecks checks) {
      this.consolidate = consolidate;
      this.checks = checks;
   }

   public TrafficContractPreview handle(PreviewTrafficContract query) {
      ConsolidatedContract contract = consolidate
            .handle(new ConsolidateTrafficContract(query.teamSpaceId(), query.flow()));
      TrafficContractDelivery delivery = new TrafficContractDelivery(contract);
      return new TrafficContractPreview(contract, delivery.file(), ContractCorrections.digest(contract.document()),
            DeliveryVerdict.of(checks.check(delivery.candidate())));
   }
}
