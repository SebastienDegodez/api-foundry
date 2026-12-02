package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.application.proposal.port.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link PreviewDelivery}: what approving the proposal would let out,
 * why, and the checks of E1.10 run now; or {@link ProposalNotFound}. Nothing is
 * stored, packed or raised.
 */
public final class PreviewDeliveryHandler {
   private final ProposalRepository proposals;
   private final DeliveryChecks checks;

   public PreviewDeliveryHandler(ProposalRepository proposals, DeliveryChecks checks) {
      this.proposals = proposals;
      this.checks = checks;
   }

   public DeliveryPreview handle(PreviewDelivery query) {
      Proposal proposal = proposals.find(query.proposalId(), query.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(query.proposalId()));
      DeliveryPreviewBuilder preview = new DeliveryPreviewBuilder();
      proposal.describeTo(preview);
      return preview.build(DeliveryVerdict.of(checks.check(proposal.deliveryCandidate())));
   }
}
