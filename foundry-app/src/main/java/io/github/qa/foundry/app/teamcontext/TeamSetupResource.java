package io.github.qa.foundry.app.teamcontext;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.design.query.FindRepositoryContractsHandler;
import io.github.qa.foundry.application.design.query.FoundContracts;
import io.github.qa.foundry.application.teamcontext.command.SetUpTeamSpaceHandler;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamSetup;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamSetupHandler;
import io.github.qa.foundry.application.teamcontext.query.SetupOverview;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.PUT;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.QueryParam;
import jakarta.ws.rs.core.MediaType;
import java.util.List;

/** The first launch of the caller's team space, stand-alone (E5.6). */
@Path("/api/team-space/setup")
@Produces(MediaType.APPLICATION_JSON)
public class TeamSetupResource {
   private final RetrieveTeamSetupHandler retrieve;
   private final SetUpTeamSpaceHandler setUp;
   private final FindRepositoryContractsHandler find;
   private final CallerTeamSpace caller;

   public TeamSetupResource(RetrieveTeamSetupHandler retrieve, SetUpTeamSpaceHandler setUp,
         FindRepositoryContractsHandler find, CallerTeamSpace caller) {
      this.retrieve = retrieve;
      this.setUp = setUp;
      this.find = find;
      this.caller = caller;
   }

   @GET
   public SetupOverview setup() {
      return retrieve.handle(new RetrieveTeamSetup(caller.teamSpaceId()));
   }

   @PUT
   @Consumes(MediaType.APPLICATION_JSON)
   public SetupOverview setUp(SetupChoices choices) {
      return new SetupOverview(null, false, null, null, null, null, false, false, null);
   }

   @GET
   @Path("contracts")
   public FoundContracts contracts(@QueryParam("repository") String repository, @QueryParam("files") String files) {
      return new FoundContracts(0, List.of());
   }
}
