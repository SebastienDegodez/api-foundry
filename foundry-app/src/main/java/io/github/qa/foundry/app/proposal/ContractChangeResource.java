package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.proposal.query.ContractChangeHistory;
import io.github.qa.foundry.application.proposal.query.ListContractChanges;
import io.github.qa.foundry.application.proposal.query.ListContractChangesHandler;
import io.github.qa.foundry.domain.proposal.ContractChangeDelivered;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.MediaType;
import java.util.List;

/**
 * The pull requests the caller's team space opened to correct or update a
 * contract (E1.13, PRD §11 Audit; PRD §19 Vue d'ensemble, zone 8), most recent
 * first. Read only.
 */
@Path("/api/contract-changes")
@Produces(MediaType.APPLICATION_JSON)
public class ContractChangeResource {
   private final ListContractChangesHandler listChanges;
   private final CallerTeamSpace caller;

   public ContractChangeResource(ListContractChangesHandler listChanges, CallerTeamSpace caller) {
      this.listChanges = listChanges;
      this.caller = caller;
   }

   @GET
   public ContractChangesView list() {
      ContractChangeHistory history = listChanges.handle(new ListContractChanges(caller.teamSpaceId()));
      return new ContractChangesView(history.deliveries().stream().map(ChangeView::of).toList());
   }

   /** The pull requests, most recent first. */
   public record ContractChangesView(List<ChangeView> changes) {
   }

   /**
    * One pull request: how it changes which file, where it is, who opened it and
    * when.
    */
   public record ChangeView(String change, String file, String address, String reviewer, String openedAt) {
      static ChangeView of(ContractChangeDelivered delivered) {
         return new ChangeView(delivered.changed().change().text(), delivered.changed().file().value(),
               delivered.delivered().address().value(), delivered.delivered().stamp().reviewer().name(),
               delivered.delivered().stamp().decidedAt().toString());
      }
   }
}
