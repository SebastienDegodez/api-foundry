package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.design.api.TransitionCoverage.MissingTransition;
import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.application.design.port.WorkflowContracts;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDisabledAlgorithms;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDisabledAlgorithmsHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinksHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamTransitions;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamTransitionsHandler;
import io.github.qa.foundry.domain.design.DeclaredTransition;
import io.github.qa.foundry.domain.design.DeclaredTransitions;
import io.github.qa.foundry.domain.design.LifecycleCoverage;
import io.github.qa.foundry.domain.design.LinkedContract;
import io.github.qa.foundry.domain.design.StateTransition;
import io.github.qa.foundry.domain.design.StateTransitionsV1;
import io.github.qa.foundry.domain.design.WorkflowContract;
import java.util.Optional;

/**
 * Handles {@link ReportTransitionCoverage} (E3.5): the lifecycles
 * {@code state.transitions v1} reads in the contract, their transitions
 * described along the contract's and the team's links, with the transitions the
 * team declares; covered on possible, the declared ones no example describes
 * named. None when the team switched {@code state.transitions} off (E1.12). A
 * contract that is not OpenAPI 3.x reports none on none: the coverage never
 * fails on it. Nothing is stored.
 */
public final class ReportTransitionCoverageHandler {
   private final WorkflowContracts contracts;
   private final TeamDeclaredLinks links;
   private final RetrieveTeamTransitionsHandler transitions;
   private final RetrieveDisabledAlgorithmsHandler disabled;
   private final StateTransitionsV1 algorithm = new StateTransitionsV1();

   public ReportTransitionCoverageHandler(WorkflowContracts contracts, RetrieveTeamLinksHandler links,
         RetrieveTeamTransitionsHandler transitions, RetrieveDisabledAlgorithmsHandler disabled) {
      this.disabled = disabled;
      this.contracts = contracts;
      this.links = new TeamDeclaredLinks(links);
      this.transitions = transitions;
   }

   public TransitionCoverage handle(ReportTransitionCoverage query) {
      if (disabled.handle(new RetrieveDisabledAlgorithms(query.teamSpaceId())).disables(StateTransitionsV1.ALGORITHM)) {
         return TransitionCoverage.none();
      }
      return read(query).map(
            contract -> view(algorithm.lifecycles(new LinkedContract(contract, links.of(query.teamSpaceId(), contract)))
                  .coverage(declared(query))))
            .orElse(TransitionCoverage.none());
   }

   private Optional<WorkflowContract> read(ReportTransitionCoverage query) {
      try {
         return Optional.of(contracts.read(query.contract()));
      } catch (ContractNotSupported unreadable) {
         return Optional.empty();
      }
   }

   private DeclaredTransitions declared(ReportTransitionCoverage query) {
      return new DeclaredTransitions(transitions.handle(new RetrieveTeamTransitions(query.teamSpaceId())).transitions()
            .stream().map(declared -> new DeclaredTransition(declared.field(),
                  new StateTransition(declared.from(), declared.to())))
            .toList());
   }

   private static TransitionCoverage view(LifecycleCoverage coverage) {
      return new TransitionCoverage(coverage.tally().covered(), coverage.tally().possible(),
            coverage.missing().stream().map(missing -> new MissingTransition(missing.field(),
                  missing.transition().from(), missing.transition().to())).toList());
   }
}
