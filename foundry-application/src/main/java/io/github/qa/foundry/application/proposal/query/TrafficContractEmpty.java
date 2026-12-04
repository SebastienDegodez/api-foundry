package io.github.qa.foundry.application.proposal.query;

/**
 * The OpenAPI consolidated from the flow has no operation: no path pattern of
 * the flow is confirmed yet (E2.12); nothing is delivered.
 */
public final class TrafficContractEmpty extends RuntimeException {
   private final String flow;

   public TrafficContractEmpty(String flow) {
      super("The contract of " + flow + " has no operation yet");
      this.flow = flow;
   }

   public String flow() {
      return flow;
   }
}
