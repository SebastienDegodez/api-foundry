package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ConformanceFindings;
import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;
import io.github.qa.foundry.domain.proposal.ValueConformance;

/**
 * Handles {@link ValidateEditedValue}: what the schema of the contract says of
 * the edited value, through the {@link ValueConformance} (E5.5); or
 * {@link ProposalNotFound}. Nothing is stored, nothing raised.
 */
public final class ValidateEditedValueHandler {
   private final ProposalRepository proposals;
   private final ValueConformance conformance;

   public ValidateEditedValueHandler(ProposalRepository proposals, ValueConformance conformance) {
      this.proposals = proposals;
      this.conformance = conformance;
   }

   public ConformanceFindings handle(ValidateEditedValue query) {
      return proposals.find(query.proposalId(), query.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(query.proposalId())).judge(query.key(), query.edit(), conformance);
   }
}
