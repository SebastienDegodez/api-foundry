package io.github.qa.foundry.app.design;

import io.github.qa.foundry.app.design.ContractResource.ContractView;
import io.github.qa.foundry.application.design.query.InspectContract;
import io.github.qa.foundry.application.design.query.InspectContractHandler;
import io.github.qa.foundry.application.design.query.RetrieveRepositoryContract;
import io.github.qa.foundry.application.design.query.RetrieveRepositoryContractHandler;
import io.github.qa.foundry.domain.design.ContractLocation;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.app.shared.CallerTeamSpace;
import jakarta.ws.rs.DefaultValue;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.QueryParam;
import jakarta.ws.rs.core.MediaType;

/**
 * A contract file on a branch of a git repository, declared as the input
 * contract (E1.1): the overview of its operations.
 */
@Path("/api/repositories/contract")
@Produces(MediaType.APPLICATION_JSON)
public class RepositoryContractResource {
   private final RetrieveRepositoryContractHandler retrieveRepositoryContract;
   private final InspectContractHandler inspectContract;
   private final CallerTeamSpace caller;

   public RepositoryContractResource(RetrieveRepositoryContractHandler retrieveRepositoryContract,
         InspectContractHandler inspectContract, CallerTeamSpace caller) {
      this.retrieveRepositoryContract = retrieveRepositoryContract;
      this.inspectContract = inspectContract;
      this.caller = caller;
   }

   /**
    * The overview of the contract file at this location, for the caller's team
    * space; the forge is {@code github} unless named.
    */
   @GET
   public ContractView inspect(@QueryParam("forge") @DefaultValue("github") String forge,
         @QueryParam("repository") String repository, @QueryParam("branch") String branch,
         @QueryParam("path") String path) {
      return ContractView.of(inspectContract.handle(
            new InspectContract(retrieveRepositoryContract.handle(new RetrieveRepositoryContract(caller.teamSpaceId(),
                  ContractLocation.of(Forge.named(forge), repository, branch, path))))));
   }
}
