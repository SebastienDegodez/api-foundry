package io.github.qa.foundry.application.proposal.api;

import io.github.qa.foundry.application.proposal.query.DeliveryGate;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link CheckDelivery}: the verdict of the checks of E1.10 on what the
 * proposal would let out now, its files without the examples of rejected items
 * (E1.13) and its pull request text; or {@link ProposalNotFound}. Nothing is
 * stored, nothing raised.
 */
public final class CheckDeliveryHandler {
   private final ProposalRepository proposals;
   private final DeliveryGate gate;

   public CheckDeliveryHandler(ProposalRepository proposals, DeliveryGate gate) {
      this.proposals = proposals;
      this.gate = gate;
   }

   public DeliveryVerdict handle(CheckDelivery query) {
      ProposalId id = new ProposalId(query.proposalId());
      return DeliveryVerdict.of(gate.check(
            proposals.find(id, query.teamSpaceId()).orElseThrow(() -> new ProposalNotFound(id)), query.teamSpaceId()));
   }
}
