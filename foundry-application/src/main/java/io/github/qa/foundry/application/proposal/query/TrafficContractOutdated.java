package io.github.qa.foundry.application.proposal.query;

/**
 * The OpenAPI previewed from the flow is no longer kept: never previewed, past
 * its time or pushed out by newer previews; nothing is delivered (E1.10), the
 * person previews again.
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
