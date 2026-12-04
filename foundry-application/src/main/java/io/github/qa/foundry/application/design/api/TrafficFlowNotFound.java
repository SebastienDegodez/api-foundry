package io.github.qa.foundry.application.design.api;

/**
 * The team space observed no exchange of this flow: there is nothing to
 * consolidate (E2.4); another team's flow is never found (§11 Isolation).
 */
public final class TrafficFlowNotFound extends RuntimeException {
   private final String flow;

   public TrafficFlowNotFound(String flow) {
      super("No traffic of " + flow + " in this team space");
      this.flow = flow;
   }

   public String flow() {
      return flow;
   }
}
