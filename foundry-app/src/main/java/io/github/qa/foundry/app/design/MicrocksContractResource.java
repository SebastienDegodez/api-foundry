package io.github.qa.foundry.app.design;

import io.github.qa.foundry.app.design.ContractResource.ContractView;
import io.github.qa.foundry.application.design.query.InspectContract;
import io.github.qa.foundry.application.design.query.InspectContractHandler;
import io.github.qa.foundry.application.design.query.ListImportedApis;
import io.github.qa.foundry.application.design.query.ListImportedApisHandler;
import io.github.qa.foundry.application.design.query.RetrieveImportedContract;
import io.github.qa.foundry.application.design.query.RetrieveImportedContractHandler;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.PathParam;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import java.util.List;

/**
 * The APIs Microcks has imported, offered as input contracts (E1.1): their
 * list, and the overview of the one a person picks.
 */
@Path("/api/microcks/apis")
@Produces(MediaType.APPLICATION_JSON)
public class MicrocksContractResource {
   private final ListImportedApisHandler listImportedApis;
   private final RetrieveImportedContractHandler retrieveImportedContract;
   private final InspectContractHandler inspectContract;

   public MicrocksContractResource(ListImportedApisHandler listImportedApis,
         RetrieveImportedContractHandler retrieveImportedContract, InspectContractHandler inspectContract) {
      this.listImportedApis = listImportedApis;
      this.retrieveImportedContract = retrieveImportedContract;
      this.inspectContract = inspectContract;
   }

   @GET
   public List<ImportedApiView> list() {
      return listImportedApis.handle(new ListImportedApis()).apis().stream().map(ImportedApiView::of).toList();
   }

   @GET
   @Path("{name}/{version}")
   public ContractView inspect(@PathParam("name") String name, @PathParam("version") String version) {
      return ContractView.of(inspectContract.handle(new InspectContract(
            retrieveImportedContract.handle(new RetrieveImportedContract(ApiIdentity.of(name, version))))));
   }

   /** An API imported in Microcks as JSON: its name and version. */
   public record ImportedApiView(String name, String version) {
      static ImportedApiView of(ApiIdentity api) {
         return new ImportedApiView(api.name().value(), api.version().value());
      }
   }
}
