package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.application.proposal.port.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.RejectionFilter;

/**
 * Handles {@link CheckDelivery}: the verdict of the checks of E1.10 on the
 * proposal's delivery candidate, without the examples of rejected items
 * (E1.13), now; or {@link ProposalNotFound}. Nothing is stored, nothing raised.
 */
public final class CheckDeliveryHandler {
   private final ProposalRepository proposals;
   private final RejectionFilter rejectionFilter;
   private final DeliveryChecks checks;

   public CheckDeliveryHandler(ProposalRepository proposals, RejectionFilter rejectionFilter, DeliveryChecks checks) {
      this.proposals = proposals;
      this.rejectionFilter = rejectionFilter;
      this.checks = checks;
   }

   public DeliveryVerdict handle(CheckDelivery query) {
      ProposalId id = new ProposalId(query.proposalId());
      return DeliveryVerdict.of(checks.check(proposals.find(id, query.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(id)).deliveryCandidate(rejectionFilter)));
   }
}
