package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.proposal.query.OpenProposalsSummary;
import io.github.qa.foundry.application.proposal.query.SummarizeOpenProposals;
import io.github.qa.foundry.application.proposal.query.SummarizeOpenProposalsHandler;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;

/**
 * What waits for a decision in the caller's team space, over every proposal not
 * yet approved (E1.5; PRD §19, Vue d'ensemble, zones 1 and 5).
 */
@Path("/api/proposals/open")
@Produces(MediaType.APPLICATION_JSON)
public class OpenProposalsResource {
   private final SummarizeOpenProposalsHandler summarize;
   private final CallerTeamSpace caller;

   public OpenProposalsResource(SummarizeOpenProposalsHandler summarize, CallerTeamSpace caller) {
      this.summarize = summarize;
      this.caller = caller;
   }

   @GET
   public OpenProposalsSummary summary() {
      return summarize.handle(new SummarizeOpenProposals(caller.teamSpaceId()));
   }
}
