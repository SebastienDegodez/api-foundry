package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * No exchange of the team space matches an operation of this API, or the team
 * space has no such API: there is no candidate to propose (E2.3).
 */
public final class TrafficCandidatesNotFound extends RuntimeException {
   private final transient ApiIdentity api;

   public TrafficCandidatesNotFound(ApiIdentity api) {
      super("No traffic candidate for " + api.displayName());
      this.api = api;
   }

   public ApiIdentity api() {
      return api;
   }
}
