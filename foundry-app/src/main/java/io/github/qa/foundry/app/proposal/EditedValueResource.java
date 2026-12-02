package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.app.shared.Messages;
import io.github.qa.foundry.application.proposal.query.ValidateEditedValue;
import io.github.qa.foundry.application.proposal.query.ValidateEditedValueHandler;
import io.github.qa.foundry.domain.proposal.ProposalId;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.PathParam;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.core.Context;
import jakarta.ws.rs.core.HttpHeaders;
import jakarta.ws.rs.core.MediaType;

/**
 * The example editor of the Review screen asks, at each keystroke, what the
 * schema of the contract says of the value typed (E5.5):
 * {@code POST /api/proposals/{id}/items/validation} with the item's
 * {@code operation} and {@code itemName}, the {@code path} of the value and the
 * {@code value} typed so far, empty when the person emptied the field. Changes
 * nothing.
 */
@Path("/api/proposals/{id}/items/validation")
@Produces(MediaType.APPLICATION_JSON)
@Consumes(MediaType.APPLICATION_JSON)
public class EditedValueResource {
   private final ValidateEditedValueHandler validateEditedValue;
   private final CallerTeamSpace caller;

   public EditedValueResource(ValidateEditedValueHandler validateEditedValue, CallerTeamSpace caller) {
      this.validateEditedValue = validateEditedValue;
      this.caller = caller;
   }

   @POST
   public ConformanceView validate(@PathParam("id") String id, ItemCorrection edited, @Context HttpHeaders headers) {
      return ConformanceView.of(
            validateEditedValue.handle(new ValidateEditedValue(new ProposalId(id), caller.teamSpaceId(),
                  ItemDecision.keyOf(ItemCorrection.itemOf(edited)), ItemCorrection.edit(edited))),
            Messages.of(headers));
   }
}
