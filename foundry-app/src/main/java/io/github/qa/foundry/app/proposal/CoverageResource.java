package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.design.api.ReportTransitionCoverage;
import io.github.qa.foundry.application.design.api.ReportTransitionCoverageHandler;
import io.github.qa.foundry.application.design.api.TransitionCoverage;
import io.github.qa.foundry.application.design.query.InspectContract;
import io.github.qa.foundry.application.design.query.InspectContractHandler;
import io.github.qa.foundry.application.proposal.query.ReportOperationCoverage;
import io.github.qa.foundry.application.proposal.query.ReportOperationCoverageHandler;
import io.github.qa.foundry.application.proposal.query.ReportScenarioTraces;
import io.github.qa.foundry.application.proposal.query.ReportScenarioTracesHandler;
import io.github.qa.foundry.application.proposal.query.RetrieveSourceContract;
import io.github.qa.foundry.application.proposal.query.RetrieveSourceContractHandler;
import io.github.qa.foundry.domain.design.ContractDocument;
import io.github.qa.foundry.domain.proposal.ProposalId;
import io.github.qa.foundry.domain.shared.OperationKey;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.PathParam;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import java.util.List;
import java.util.Optional;

/**
 * The coverage of a proposal before delivery (E5.2): per technique, per
 * operation and of the Gherkin scenarios. It chains the queries the CLI chains
 * for its report (the source contract, its operations, the coverage per
 * operation), so both show the same figures (E1.6, E5.4), and the transitions
 * of the source contract's lifecycles (E3.5). The caller works in a team space
 * they belong to (PRD H12).
 */
@Path("/api/proposals/{id}/coverage")
@Produces(MediaType.APPLICATION_JSON)
public class CoverageResource {
   private final RetrieveSourceContractHandler retrieveSourceContract;
   private final InspectContractHandler inspectContract;
   private final ReportOperationCoverageHandler reportOperationCoverage;
   private final ReportScenarioTracesHandler reportScenarioTraces;
   private final ReportTransitionCoverageHandler reportTransitionCoverage;
   private final CallerTeamSpace caller;

   public CoverageResource(RetrieveSourceContractHandler retrieveSourceContract, InspectContractHandler inspectContract,
         ReportOperationCoverageHandler reportOperationCoverage, ReportScenarioTracesHandler reportScenarioTraces,
         ReportTransitionCoverageHandler reportTransitionCoverage, CallerTeamSpace caller) {
      this.retrieveSourceContract = retrieveSourceContract;
      this.inspectContract = inspectContract;
      this.reportOperationCoverage = reportOperationCoverage;
      this.reportScenarioTraces = reportScenarioTraces;
      this.reportTransitionCoverage = reportTransitionCoverage;
      this.caller = caller;
   }

   @GET
   public CoverageView coverage(@PathParam("id") String id) {
      ProposalId proposal = new ProposalId(id);
      Optional<ContractDocument> source = retrieveSourceContract
            .handle(new RetrieveSourceContract(proposal, caller.teamSpaceId()))
            .map(contract -> new ContractDocument(contract.path().value(), contract.content().value()));
      List<OperationKey> operations = source.map(this::operationsOf).orElse(List.of());
      return CoverageView.of(
            reportOperationCoverage.handle(new ReportOperationCoverage(proposal, caller.teamSpaceId(), operations)),
            reportScenarioTraces.handle(new ReportScenarioTraces(proposal, caller.teamSpaceId())),
            source.map(this::transitionsOf).orElseGet(TransitionCoverage::none));
   }

   private TransitionCoverage transitionsOf(ContractDocument contract) {
      return reportTransitionCoverage.handle(new ReportTransitionCoverage(caller.teamSpaceId(), contract));
   }

   private List<OperationKey> operationsOf(ContractDocument contract) {
      return inspectContract.handle(new InspectContract(contract)).operations();
   }
}
