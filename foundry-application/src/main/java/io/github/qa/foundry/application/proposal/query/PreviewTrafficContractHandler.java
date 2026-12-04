package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.design.api.ConsolidateTrafficContract;
import io.github.qa.foundry.application.design.api.ConsolidateTrafficContractHandler;
import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.domain.proposal.DeliveryChecks;
import java.util.List;

/** Handles {@link PreviewTrafficContract} (E2.4, E1.10). Nothing is written. */
public final class PreviewTrafficContractHandler {
   private final ConsolidateTrafficContractHandler consolidate;

   public PreviewTrafficContractHandler(ConsolidateTrafficContractHandler consolidate, DeliveryChecks checks) {
      this.consolidate = consolidate;
   }

   public TrafficContractPreview handle(PreviewTrafficContract query) {
      return new TrafficContractPreview(
            consolidate.handle(new ConsolidateTrafficContract(query.teamSpaceId(), query.flow())), "", "",
            new DeliveryVerdict(false, List.of()));
   }
}
