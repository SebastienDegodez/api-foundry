package io.github.qa.foundry.domain.teamcontext;

import java.util.Optional;

/** How a team space delivers, and the Microcks it connected, if any (E5.6). */
public record DeliveryPlan(DeliveryChannel channel, Optional<MicrocksLink> microcks) {
   /** Whether the team space works without Microcks. */
   public boolean withoutMicrocks() {
      return false;
   }
}
