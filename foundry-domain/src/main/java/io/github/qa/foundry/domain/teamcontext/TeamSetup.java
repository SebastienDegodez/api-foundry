package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.Forge;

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

   /**
    * Whether its delivery needs the Foundry GitHub App installed: pull requests on
    * GitHub; on Azure DevOps, Foundry opens them with the token an administrator
    * configured (E1.5).
    */
   public boolean requiresGitHubApp() {
      return contracts.repository().forge() == Forge.GITHUB && delivery.requiresGitHubApp();
   }
}
