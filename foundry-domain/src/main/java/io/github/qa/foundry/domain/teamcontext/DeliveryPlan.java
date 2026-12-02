package io.github.qa.foundry.domain.teamcontext;

import java.util.Optional;

/**
 * How a team space delivers its examples, and the Microcks it connected, if any
 * (E5.6).
 */
public record DeliveryPlan(DeliveryChannel channel, Optional<MicrocksLink> microcks) {
   /** Whether the team space works without Microcks: it skipped that step. */
   public boolean withoutMicrocks() {
      return microcks.isEmpty();
   }

   /** Whether its delivery needs the Foundry GitHub App installed. */
   public boolean requiresGitHubApp() {
      return channel.requiresGitHubApp();
   }
}
