package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.design.query.ContractCoverage;
import io.github.qa.foundry.application.design.query.MeasureContractCoverage;
import io.github.qa.foundry.application.design.query.MeasureContractCoverageHandler;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;

/**
 * The coverage of each contract of the caller's team space by its traffic, in
 * both directions (E2.18): zone 3 of Contract vs traffic, zone 6 of the
 * Overview. Reads only.
 */
@Path("/api/traffic/coverage")
@Produces(MediaType.APPLICATION_JSON)
public class ContractCoverageResource {
   private final MeasureContractCoverageHandler measureCoverage;
   private final CallerTeamSpace caller;

   public ContractCoverageResource(MeasureContractCoverageHandler measureCoverage, CallerTeamSpace caller) {
      this.measureCoverage = measureCoverage;
      this.caller = caller;
   }

   @GET
   public ContractCoverage coverage() {
      return measureCoverage.handle(new MeasureContractCoverage(caller.teamSpaceId()));
   }
}
