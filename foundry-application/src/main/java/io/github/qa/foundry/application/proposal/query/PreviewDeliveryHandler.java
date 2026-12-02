package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.application.proposal.api.DeliveryVerdict;
import io.github.qa.foundry.application.proposal.port.DeliveryChecks;
import io.github.qa.foundry.domain.proposal.DeliveryCandidate;
import io.github.qa.foundry.domain.proposal.Proposal;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.RejectionFilter;

/**
 * Handles {@link PreviewDelivery}: what approving the proposal would let out
 * (without the examples of rejected items, E1.13), why, and the checks of E1.10
 * run now; or {@link ProposalNotFound}. Nothing is stored, packed or raised.
 */
public final class PreviewDeliveryHandler {
   private final ProposalRepository proposals;
   private final RejectionFilter rejectionFilter;
   private final DeliveryChecks checks;

   public PreviewDeliveryHandler(ProposalRepository proposals, RejectionFilter rejectionFilter, DeliveryChecks checks) {
      this.proposals = proposals;
      this.rejectionFilter = rejectionFilter;
      this.checks = checks;
   }

   public DeliveryPreview handle(PreviewDelivery query) {
      Proposal proposal = proposals.find(query.proposalId(), query.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(query.proposalId()));
      DeliveryPreviewBuilder preview = new DeliveryPreviewBuilder();
      proposal.describeTo(preview);
      DeliveryCandidate candidate = proposal.deliveryCandidate(rejectionFilter);
      return preview.build(candidate.files(), DeliveryVerdict.of(checks.check(candidate)));
   }
}
