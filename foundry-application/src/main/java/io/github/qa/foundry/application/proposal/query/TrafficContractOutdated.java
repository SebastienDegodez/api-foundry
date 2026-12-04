package io.github.qa.foundry.application.proposal.query;

/**
 * The OpenAPI consolidated from the flow is no longer the one previewed: its
 * traffic or its path decisions changed since; nothing is delivered (E1.10).
 */
public final class TrafficContractOutdated extends RuntimeException {
   private final String flow;

   public TrafficContractOutdated(String flow) {
      super("The contract of " + flow + " changed since it was previewed");
      this.flow = flow;
   }

   public String flow() {
      return flow;
   }
}
