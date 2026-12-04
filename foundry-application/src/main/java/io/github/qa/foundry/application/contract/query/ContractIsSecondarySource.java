package io.github.qa.foundry.application.contract.query;

/**
 * Refusal: that contract is the secondary source of its API, which Foundry
 * compares with its primary source and never changes (E2.4). The core returns
 * the reason, the key of the contract and the key of its primary copy; the
 * entry point picks the message.
 */
public final class ContractIsSecondarySource extends RuntimeException {
   private final String contract;
   private final String primary;

   public ContractIsSecondarySource(String contract, String primary) {
      super("ContractIsSecondarySource");
      this.contract = contract;
      this.primary = primary;
   }

   public String contract() {
      return contract;
   }

   /** The key of the primary copy: {@code microcks:Order API-1.3.yaml}. */
   public String primary() {
      return primary;
   }
}
