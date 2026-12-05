package io.github.qa.foundry.app.design;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.design.query.AlgorithmList;
import io.github.qa.foundry.application.design.query.ListAlgorithms;
import io.github.qa.foundry.application.design.query.ListAlgorithmsHandler;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;

/**
 * The algorithm catalogue of the caller's team space (E1.12): zone 2 of the
 * Context screen, each algorithm with its version and whether the team keeps it
 * on. Read only; the list is the catalogue loaded at start-up, the state is the
 * team's own configuration.
 */
@Path("/api/algorithms")
@Produces(MediaType.APPLICATION_JSON)
public class AlgorithmResource {
   private final ListAlgorithmsHandler listAlgorithms;
   private final CallerTeamSpace caller;

   public AlgorithmResource(ListAlgorithmsHandler listAlgorithms, CallerTeamSpace caller) {
      this.listAlgorithms = listAlgorithms;
      this.caller = caller;
   }

   @GET
   public AlgorithmList algorithms() {
      return listAlgorithms.handle(new ListAlgorithms(caller.teamSpaceId()));
   }
}
