package io.github.qa.foundry.app.traffic;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.design.query.FieldDivergenceList;
import io.github.qa.foundry.application.design.query.ListFieldDivergences;
import io.github.qa.foundry.application.design.query.ListFieldDivergencesHandler;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;

/**
 * The field-level divergences between each contract of the caller's team space
 * and its traffic (E2.9, E2.11): zones 2 and 3 of the Contract vs traffic
 * screen and the divergence detail (PRD §19). Translates the request into the
 * query; the rules live in Test design.
 */
@Path("/api/traffic/divergences")
@Produces(MediaType.APPLICATION_JSON)
public class DivergencesResource {
   private final ListFieldDivergencesHandler listFieldDivergences;
   private final CallerTeamSpace caller;

   public DivergencesResource(ListFieldDivergencesHandler listFieldDivergences, CallerTeamSpace caller) {
      this.listFieldDivergences = listFieldDivergences;
      this.caller = caller;
   }

   @GET
   public FieldDivergenceList divergences() {
      return listFieldDivergences.handle(new ListFieldDivergences(caller.teamSpaceId()));
   }
}
