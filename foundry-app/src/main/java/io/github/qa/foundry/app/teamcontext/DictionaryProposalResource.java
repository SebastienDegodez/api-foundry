package io.github.qa.foundry.app.teamcontext;

import io.github.qa.foundry.app.proposal.CallerReviewer;
import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.design.command.DiscardObservedValue;
import io.github.qa.foundry.application.design.command.DiscardObservedValueHandler;
import io.github.qa.foundry.application.design.query.DictionaryProposalList;
import io.github.qa.foundry.application.design.query.ListDictionaryProposals;
import io.github.qa.foundry.application.design.query.ListDictionaryProposalsHandler;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import java.util.Optional;

/**
 * The values of the caller's traffic proposed to its dictionaries as the
 * Context screen shows them (E4.7, zone 4): each with its field, its count and
 * its dictionary; a proposed value discarded for good. Promoting a value is a
 * team folder change ({@code TeamFolderResource}): it leaves only as a pull
 * request. A body that names no proposed value, an absent one included, is not
 * found (404), never a server error.
 */
@Path("/api/dictionary-proposals")
@Produces(MediaType.APPLICATION_JSON)
public class DictionaryProposalResource {
   private final ListDictionaryProposalsHandler proposals;
   private final DiscardObservedValueHandler discard;
   private final CallerTeamSpace caller;
   private final CallerReviewer reviewer;

   public DictionaryProposalResource(ListDictionaryProposalsHandler proposals, DiscardObservedValueHandler discard,
         CallerTeamSpace caller, CallerReviewer reviewer) {
      this.proposals = proposals;
      this.discard = discard;
      this.caller = caller;
      this.reviewer = reviewer;
   }

   @GET
   public DictionaryProposalList list() {
      return proposals.handle(new ListDictionaryProposals(caller.teamSpaceId()));
   }

   @POST
   @Path("discard")
   @Consumes(MediaType.APPLICATION_JSON)
   public DictionaryProposalList discard(ObservedValueInput input) {
      ObservedValueInput given = Optional.ofNullable(input).orElse(new ObservedValueInput(null, null));
      discard.handle(
            new DiscardObservedValue(caller.teamSpaceId(), given.field(), given.value(), reviewer.reviewer().name()));
      return list();
   }

   /** A value observed in traffic as JSON: its field and its value. */
   public record ObservedValueInput(String field, String value) {
   }
}
