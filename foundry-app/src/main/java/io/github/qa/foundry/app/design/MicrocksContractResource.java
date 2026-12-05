package io.github.qa.foundry.app.design;

import io.github.qa.foundry.app.design.ContractResource.ContractView;
import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.design.api.OwnedApi;
import io.github.qa.foundry.application.design.query.InspectContract;
import io.github.qa.foundry.application.design.query.InspectContractHandler;
import io.github.qa.foundry.application.design.query.ListImportedApis;
import io.github.qa.foundry.application.design.query.ListImportedApisHandler;
import io.github.qa.foundry.application.design.query.RetrieveImportedContract;
import io.github.qa.foundry.application.design.query.RetrieveImportedContractHandler;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.PathParam;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import java.util.List;

/**
 * The APIs Microcks has imported, offered as input contracts (E1.1): their
 * list, every API whatever its owner, each with the team spaces it belongs to,
 * whether the caller's team may change it and its labels (API ownership rule),
 * and the overview of the one a person picks.
 */
@Path("/api/microcks/apis")
@Produces(MediaType.APPLICATION_JSON)
public class MicrocksContractResource {
   private final ListImportedApisHandler listImportedApis;
   private final RetrieveImportedContractHandler retrieveImportedContract;
   private final InspectContractHandler inspectContract;
   private final CallerTeamSpace caller;

   public MicrocksContractResource(ListImportedApisHandler listImportedApis,
         RetrieveImportedContractHandler retrieveImportedContract, InspectContractHandler inspectContract,
         CallerTeamSpace caller) {
      this.caller = caller;
      this.listImportedApis = listImportedApis;
      this.retrieveImportedContract = retrieveImportedContract;
      this.inspectContract = inspectContract;
   }

   @GET
   public List<ImportedApiView> list() {
      TeamSpaceId teamSpaceId = caller.teamSpaceId();
      return listImportedApis.handle(new ListImportedApis()).apis().stream()
            .map(api -> ImportedApiView.of(api, teamSpaceId)).toList();
   }

   @GET
   @Path("{name}/{version}")
   public ContractView inspect(@PathParam("name") String name, @PathParam("version") String version) {
      return ContractView.of(inspectContract.handle(new InspectContract(
            retrieveImportedContract.handle(new RetrieveImportedContract(ApiIdentity.of(name, version))))));
   }

   /**
    * An API imported in Microcks as JSON: its name and version, the team spaces it
    * belongs to (none: common), whether it is the caller's team's own, whether the
    * caller's team may change it, its Microcks labels, and whether its owner is
    * unknown (an importer lost its link to it: no team changes it).
    */
   public record ImportedApiView(String name, String version, List<String> owners, boolean common, boolean mine,
         boolean changeable, List<String> labels, boolean ownerUnknown) {
      static ImportedApiView of(OwnedApi owned, TeamSpaceId caller) {
         return new ImportedApiView(owned.api().name().value(), owned.api().version().value(),
               owned.owner().teams().stream().map(TeamSpaceId::value).toList(), owned.owner().isCommon(),
               owned.owner().teams().contains(caller), owned.owner().admits(caller), owned.labels(),
               owned.owner().isUnknown());
      }
   }
}
