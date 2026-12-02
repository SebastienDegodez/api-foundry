package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.application.proposal.port.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import java.util.List;

/** Handles {@link CheckDelivery}. */
public final class CheckDeliveryHandler {
   private final ProposalRepository proposals;
   private final DeliveryChecks checks;

   public CheckDeliveryHandler(ProposalRepository proposals, DeliveryChecks checks) {
      this.proposals = proposals;
      this.checks = checks;
   }

   public DeliveryVerdict handle(CheckDelivery query) {
      return new DeliveryVerdict(true, List.of());
   }
}
