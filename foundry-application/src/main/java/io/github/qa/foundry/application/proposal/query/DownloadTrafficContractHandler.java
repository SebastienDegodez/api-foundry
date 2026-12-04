package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ConsolidateTrafficContract;
import io.github.qa.foundry.application.design.api.ConsolidateTrafficContractHandler;
import io.github.qa.foundry.application.design.api.ConsolidatedContract;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;

/**
 * Handles {@link DownloadTrafficContract} (E2.4, E1.10): the flow is
 * consolidated again, up to the calls the preview read, and its document must
 * be the one previewed ({@link TrafficContractOutdated}), have an operation
 * ({@link TrafficContractEmpty}) and pass the checks of E1.10
 * ({@code DeliveryBlocked}), so that the file is always the one the person
 * read. Nothing is written.
 */
public final class DownloadTrafficContractHandler {
   private final ConsolidateTrafficContractHandler consolidate;
   private final DeliveryChecks checks;

   public DownloadTrafficContractHandler(ConsolidateTrafficContractHandler consolidate, DeliveryChecks checks) {
      this.consolidate = consolidate;
      this.checks = checks;
   }

   public TrafficContractFile handle(DownloadTrafficContract query) {
      ConsolidatedContract contract = consolidate
            .handle(new ConsolidateTrafficContract(query.teamSpaceId(), query.flow(), query.until()));
      if (!ContractCorrections.digest(contract.document()).equals(query.previewed())) {
         throw new TrafficContractOutdated(query.flow());
      }
      if (contract.empty()) {
         throw new TrafficContractEmpty(query.flow());
      }
      TrafficContractDelivery delivery = new TrafficContractDelivery(contract);
      delivery.candidate().checkedWith(checks);
      return new TrafficContractFile(delivery.file(), contract.document());
   }
}
