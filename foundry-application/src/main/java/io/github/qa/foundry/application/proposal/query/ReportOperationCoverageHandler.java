package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ProposalRepository;
import java.util.List;

/**
 * Handles {@link ReportOperationCoverage}: reads the proposal of the team
 * space; nothing is stored, no event is raised.
 */
public final class ReportOperationCoverageHandler {
   private final ProposalRepository proposals;

   public ReportOperationCoverageHandler(ProposalRepository proposals) {
      this.proposals = proposals;
   }

   public OperationCoverageReport handle(ReportOperationCoverage query) {
      return new OperationCoverageReport(List.of());
   }
}
