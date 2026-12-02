package io.github.qa.foundry.domain.teamcontext;

/**
 * The choices of a team space's first launch (E5.6): where its contracts live
 * and how it delivers. The AI stays « none »: providers are enabled by an
 * administrator, and generation never needs one.
 */
public record TeamSetup(ContractSource contracts, DeliveryPlan delivery) {
   /** Whether the team space works without Microcks. */
   public boolean withoutMicrocks() {
      return delivery.withoutMicrocks();
   }

   /** Whether its delivery needs the Foundry GitHub App installed. */
   public boolean requiresGitHubApp() {
      return delivery.requiresGitHubApp();
   }
}
