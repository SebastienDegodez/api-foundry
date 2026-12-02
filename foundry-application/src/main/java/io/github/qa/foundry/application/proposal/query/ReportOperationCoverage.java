package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.OperationKey;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * Query: the coverage per operation of what a proposal would let out, for the
 * operations of its contract, in their order (E1.6, E5.2).
 */
public record ReportOperationCoverage(ProposalId proposalId, TeamSpaceId teamSpaceId, List<OperationKey> operations) {
   public ReportOperationCoverage {
      operations = List.copyOf(operations);
   }
}
