package io.github.qa.foundry.app.teamcontext;

import io.github.qa.foundry.app.proposal.CallerReviewer;
import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.teamcontext.command.DiscardLearnedValue;
import io.github.qa.foundry.application.teamcontext.command.DiscardLearnedValueHandler;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamMemory;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamMemoryHandler;
import io.github.qa.foundry.application.teamcontext.query.TeamMemoryOverview;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import java.util.Optional;

/**
 * The memory of the caller's team space as the Context screen shows it (E4.2,
 * zone 4): the values proposed for promotion with their confirmations and the
 * files already promoted; a proposed value discarded for good. Promoting a
 * value is a team folder change ({@code TeamFolderResource}): it leaves only as
 * a pull request. A body that names no proposed value, an absent one included,
 * is not found (404), never a server error.
 */
@Path("/api/team-memory")
@Produces(MediaType.APPLICATION_JSON)
public class TeamMemoryResource {
   private final RetrieveTeamMemoryHandler retrieveMemory;
   private final DiscardLearnedValueHandler discard;
   private final CallerTeamSpace caller;
   private final CallerReviewer reviewer;

   public TeamMemoryResource(RetrieveTeamMemoryHandler retrieveMemory, DiscardLearnedValueHandler discard,
         CallerTeamSpace caller, CallerReviewer reviewer) {
      this.retrieveMemory = retrieveMemory;
      this.discard = discard;
      this.caller = caller;
      this.reviewer = reviewer;
   }

   @GET
   public TeamMemoryOverview overview() {
      return retrieveMemory.handle(new RetrieveTeamMemory(caller.teamSpaceId()));
   }

   @POST
   @Path("discard")
   @Consumes(MediaType.APPLICATION_JSON)
   public TeamMemoryOverview discard(LearnedValueInput input) {
      LearnedValueInput given = Optional.ofNullable(input).orElse(new LearnedValueInput(null, null));
      discard.handle(
            new DiscardLearnedValue(caller.teamSpaceId(), given.field(), given.value(), reviewer.reviewer().name()));
      return overview();
   }

   /** A learned value as JSON: its field and its value. */
   public record LearnedValueInput(String field, String value) {
   }
}
