package io.github.qa.foundry.application.contract.query;

/**
 * Refusal: no audit of that contract key in the caller's team space (E1.9). The
 * core returns the reason and the key; the entry point picks the message.
 */
public final class ContractAuditNotFound extends RuntimeException {
   private final String contract;

   public ContractAuditNotFound(String contract) {
      super("ContractAuditNotFound");
      this.contract = contract;
   }

   public String contract() {
      return contract;
   }
}
