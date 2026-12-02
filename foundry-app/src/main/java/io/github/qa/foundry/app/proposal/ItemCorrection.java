package io.github.qa.foundry.app.proposal;

import io.github.qa.foundry.domain.proposal.Correction;
import jakarta.ws.rs.BadRequestException;
import java.util.Optional;

/**
 * A correction as JSON (E5.1): the item, by its operation and name, the path of
 * the value ({@code request.body.price}) and the new value as JSON text
 * ({@code 0.10}). Who corrects is never read from the body: it is the signed-in
 * user.
 */
public record ItemCorrection(String operation, String itemName, String path, String value) {
   /** The decided item, as {@link ItemDecision} reads it. */
   ItemDecision item() {
      return Optional.ofNullable(this).map(body -> new ItemDecision(body.operation(), body.itemName(), null))
            .orElse(null);
   }

   /**
    * The correction; a body without its path or its value is a bad request (400).
    */
   static Correction of(ItemCorrection body) {
      return Optional.ofNullable(body).filter(given -> given.path() != null && !given.path().isBlank())
            .filter(given -> given.value() != null).map(given -> new Correction(given.path(), given.value()))
            .orElseThrow(() -> new BadRequestException("path and value are required"));
   }
}
