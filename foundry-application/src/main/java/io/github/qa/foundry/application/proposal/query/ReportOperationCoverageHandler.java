package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalNotFound;
import io.github.qa.foundry.domain.proposal.ProposalRepository;

/**
 * Handles {@link ReportOperationCoverage}: for each operation given, in its
 * order, the techniques of the proposal's items that would leave; or
 * {@link ProposalNotFound}. Nothing is stored, no event is raised.
 */
public final class ReportOperationCoverageHandler {
   private final ProposalRepository proposals;

   public ReportOperationCoverageHandler(ProposalRepository proposals) {
      this.proposals = proposals;
   }

   public OperationCoverageReport handle(ReportOperationCoverage query) {
      TechniquesByOperation techniques = new TechniquesByOperation();
      proposals.find(query.proposalId(), query.teamSpaceId())
            .orElseThrow(() -> new ProposalNotFound(query.proposalId())).describeTo(techniques);
      return new OperationCoverageReport(query.operations().stream().map(techniques::coverageOf).toList());
   }
}
