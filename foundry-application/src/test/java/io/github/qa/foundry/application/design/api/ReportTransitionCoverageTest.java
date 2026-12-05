package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.application.feature.teamspace.InMemoryTeamFolder;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDisabledAlgorithmsHandler;
import static org.junit.jupiter.api.Assertions.assertEquals;

import io.github.qa.foundry.application.design.port.ContractNotSupported;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamLinksHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTeamTransitionsHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamTransitionFiles.DeclaredTransition;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.design.WorkflowContract;
import io.github.qa.foundry.domain.design.WorkflowOperations;
import io.github.qa.foundry.domain.design.WorkflowSource;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;
import org.junit.jupiter.api.Test;

/**
 * The transition coverage never fails on its contract (E3.5): one that is not
 * OpenAPI 3.x, or one without lifecycle, reports none on none, whatever the
 * team declares.
 */
class ReportTransitionCoverageTest {
   private static final ReportTransitionCoverage QUERY = new ReportTransitionCoverage(new TeamSpaceId("orders-team"),
         new ContractDocument("order-api.proto", "syntax = \"proto3\";"));
   private static final RetrieveTeamTransitionsHandler DECLARED = new RetrieveTeamTransitionsHandler(
         team -> List.of(new DeclaredTransition("status", "PENDING", "CANCELLED")));
   private static final RetrieveTeamLinksHandler NO_LINK = new RetrieveTeamLinksHandler(team -> List.of());

   private static final RetrieveDisabledAlgorithmsHandler OFF_NOTHING = new RetrieveDisabledAlgorithmsHandler(
         new InMemoryTeamFolder());

   @Test
   void aContractThatIsNotOpenApiReportsNoneOnNone() {
      ReportTransitionCoverageHandler handler = new ReportTransitionCoverageHandler(contract -> {
         throw new ContractNotSupported(contract.name());
      }, NO_LINK, DECLARED, OFF_NOTHING);

      assertEquals(new TransitionCoverage(0, 0, List.of()), handler.handle(QUERY));
   }

   @Test
   void aContractWithoutLifecycleReportsNoneOnNone() {
      ReportTransitionCoverageHandler handler = new ReportTransitionCoverageHandler(
            contract -> new WorkflowContract(new WorkflowSource("order-api", "order-api.yaml"),
                  new WorkflowOperations(List.of())),
            NO_LINK, DECLARED, OFF_NOTHING);

      assertEquals(TransitionCoverage.none(), handler.handle(QUERY));
   }
}
