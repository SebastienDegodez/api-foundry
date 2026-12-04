package io.github.qa.foundry.application.design.api;

import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * A rule binds this flow to one of the team's own or common contracts: it has a
 * contract, Foundry compares it with that contract instead of consolidating one
 * (E2.4).
 */
public final class TrafficFlowBound extends RuntimeException {
   private final String flow;
   private final transient ApiIdentity api;

   public TrafficFlowBound(String flow, ApiIdentity api) {
      super(flow + " is bound to " + api.displayName());
      this.flow = flow;
      this.api = api;
   }

   public String flow() {
      return flow;
   }

   public ApiIdentity api() {
      return api;
   }
}
