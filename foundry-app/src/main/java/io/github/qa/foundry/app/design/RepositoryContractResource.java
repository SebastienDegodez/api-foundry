package io.github.qa.foundry.app.design;

import io.github.qa.foundry.app.design.ContractResource.ContractView;
import io.github.qa.foundry.application.design.query.InspectContract;
import io.github.qa.foundry.application.design.query.InspectContractHandler;
import io.github.qa.foundry.application.design.query.RetrieveRepositoryContract;
import io.github.qa.foundry.application.design.query.RetrieveRepositoryContractHandler;
import io.github.qa.foundry.domain.design.ContractLocation;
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

   public RepositoryContractResource(RetrieveRepositoryContractHandler retrieveRepositoryContract,
         InspectContractHandler inspectContract) {
      this.retrieveRepositoryContract = retrieveRepositoryContract;
      this.inspectContract = inspectContract;
   }

   @GET
   public ContractView inspect(@QueryParam("repository") String repository, @QueryParam("branch") String branch,
         @QueryParam("path") String path) {
      return ContractView.of(inspectContract.handle(new InspectContract(retrieveRepositoryContract
            .handle(new RetrieveRepositoryContract(ContractLocation.of(repository, branch, path))))));
   }
}
