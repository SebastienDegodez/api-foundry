package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.application.proposal.port.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import java.util.List;

/** Handles {@link PreviewDelivery}. */
public final class PreviewDeliveryHandler {
   private final ProposalRepository proposals;
   private final DeliveryChecks checks;

   public PreviewDeliveryHandler(ProposalRepository proposals, DeliveryChecks checks) {
      this.proposals = proposals;
      this.checks = checks;
   }

   public DeliveryPreview handle(PreviewDelivery query) {
      return new DeliveryPreview(query.proposalId(), null, List.of(), List.of(), new DeliveryVerdict(false, List.of()),
            false);
   }
}
