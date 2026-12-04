package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ConsolidateTrafficContractHandler;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;

/**
 * Handles {@link DownloadTrafficContract} (E2.4, E1.10). Nothing is written.
 */
public final class DownloadTrafficContractHandler {
   public DownloadTrafficContractHandler(ConsolidateTrafficContractHandler consolidate, DeliveryChecks checks) {
   }

   public TrafficContractFile handle(DownloadTrafficContract query) {
      return new TrafficContractFile("", "");
   }
}
