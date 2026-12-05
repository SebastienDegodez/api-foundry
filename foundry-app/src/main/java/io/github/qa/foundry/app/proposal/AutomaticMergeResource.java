package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.proposal.query.AutomaticMergeReview;
import io.github.qa.foundry.application.proposal.query.RetrieveAutomaticMerge;
import io.github.qa.foundry.application.proposal.query.RetrieveAutomaticMergeHandler;
import io.github.qa.foundry.domain.proposal.MergeState;
import io.github.qa.foundry.domain.proposal.MergeStatus;
import io.github.qa.foundry.domain.proposal.MergeStopCause;
import io.github.qa.foundry.domain.proposal.ProposalId;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.PathParam;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import java.util.Locale;

/**
 * The automatic merge of a proposal of the caller's team space (E4.3, §19 Revue
 * zone 1): whether the team allows it, and, once Foundry took its pull request,
 * where the merge stands. Read only: nothing here merges.
 */
@Path("/api/proposals/{id}/automatic-merge")
@Produces(MediaType.APPLICATION_JSON)
public class AutomaticMergeResource {
   private final RetrieveAutomaticMergeHandler retrieve;
   private final CallerTeamSpace caller;

   public AutomaticMergeResource(RetrieveAutomaticMergeHandler retrieve, CallerTeamSpace caller) {
      this.retrieve = retrieve;
      this.caller = caller;
   }

   @GET
   public AutomaticMergeView retrieve(@PathParam("id") String id) {
      return AutomaticMergeView
            .of(retrieve.handle(new RetrieveAutomaticMerge(new ProposalId(id), caller.teamSpaceId())));
   }

   /**
    * As JSON: {@code allowed}; {@code state} {@code none}, {@code awaiting},
    * {@code merged} or {@code stopped}; the pull request's address; the cause of a
    * stop ({@code forge-refused}); the merge commit or the forge's words. A merge
    * the rule asked the forge for, not confirmed yet, still awaits it.
    */
   public record AutomaticMergeView(boolean allowed, String state, String address, String cause, String detail) {
      static AutomaticMergeView of(AutomaticMergeReview review) {
         return new AutomaticMergeView(review.allowed(), review.status().map(AutomaticMergeView::shown).orElse("none"),
               review.pullRequest().map(pullRequest -> pullRequest.address().toString()).orElse(null),
               review.status().flatMap(status -> status.outcome().cause()).map(MergeStopCause::code).orElse(null),
               review.status().map(MergeStatus::outcome).map(outcome -> outcome.words())
                     .filter(words -> !words.isBlank()).orElse(null));
      }

      private static String shown(MergeStatus status) {
         MergeState state = status.state() == MergeState.MERGING ? MergeState.AWAITING : status.state();
         return state.name().toLowerCase(Locale.ROOT);
      }
   }
}
