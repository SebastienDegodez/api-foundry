package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.proposal.query.ListDecisions;
import io.github.qa.foundry.application.proposal.query.ListDecisionsHandler;
import io.github.qa.foundry.domain.proposal.ProposalId;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.QueryParam;
import jakarta.ws.rs.core.MediaType;
import java.util.Optional;

/**
 * The decision journal of the caller's team space (E1.13, PRD §11 Audit),
 * filtered on one proposal with {@code ?proposal=<id>}.
 */
@Path("/api/decisions")
@Produces(MediaType.APPLICATION_JSON)
public class DecisionResource {
   private final ListDecisionsHandler listDecisions;
   private final CallerTeamSpace caller;

   public DecisionResource(ListDecisionsHandler listDecisions, CallerTeamSpace caller) {
      this.listDecisions = listDecisions;
      this.caller = caller;
   }

   @GET
   public DecisionHistoryView list(@QueryParam("proposal") String proposal) {
      return DecisionHistoryView.of(listDecisions.handle(new ListDecisions(caller.teamSpaceId(),
            Optional.ofNullable(proposal).filter(id -> !id.isBlank()).map(ProposalId::new))));
   }
}
