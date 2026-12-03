package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * The API is not in a repository bound to the team space, and Foundry cannot
 * tell yet which team owns it: its traffic candidates are not proposed, so that
 * a team never changes another team's API (E2.3, API ownership).
 */
public final class TrafficApiOwnerUnknown extends RuntimeException {
   private final transient ApiIdentity api;

   public TrafficApiOwnerUnknown(ApiIdentity api) {
      super("The owner of " + api.displayName() + " is unknown");
      this.api = api;
   }

   public ApiIdentity api() {
      return api;
   }
}
