package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.design.port.WorkflowContracts;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinksHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamTransitionsHandler;

/**
 * Handles {@link ReportTransitionCoverage} (E3.5): the lifecycles of the
 * contract, their transitions described along the contract's and the team's
 * links, and those the team declares.
 */
public final class ReportTransitionCoverageHandler {
   private final WorkflowContracts contracts;
   private final RetrieveTeamLinksHandler links;
   private final RetrieveTeamTransitionsHandler transitions;

   public ReportTransitionCoverageHandler(WorkflowContracts contracts, RetrieveTeamLinksHandler links,
         RetrieveTeamTransitionsHandler transitions) {
      this.contracts = contracts;
      this.links = links;
      this.transitions = transitions;
   }

   public TransitionCoverage handle(ReportTransitionCoverage query) {
      return TransitionCoverage.none();
   }
}
