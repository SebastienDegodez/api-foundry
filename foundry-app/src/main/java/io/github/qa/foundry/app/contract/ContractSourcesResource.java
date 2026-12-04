package io.github.qa.foundry.app.contract;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.contract.query.ContractSourceList;
import io.github.qa.foundry.application.contract.query.ListContractSources;
import io.github.qa.foundry.application.contract.query.ListContractSourcesHandler;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;

/**
 * The primary and secondary source of each contract of the caller's team space,
 * the secondary compared with its primary (E2.4): zone 2 of the Sources screen,
 * zone 4 of Contract vs traffic. Reads only.
 */
@Path("/api/contracts/sources")
@Produces(MediaType.APPLICATION_JSON)
public class ContractSourcesResource {
   private final ListContractSourcesHandler listContractSources;
   private final CallerTeamSpace caller;

   public ContractSourcesResource(ListContractSourcesHandler listContractSources, CallerTeamSpace caller) {
      this.listContractSources = listContractSources;
      this.caller = caller;
   }

   @GET
   public ContractSourceList sources() {
      return listContractSources.handle(new ListContractSources(caller.teamSpaceId()));
   }
}
