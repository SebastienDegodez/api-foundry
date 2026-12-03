package io.github.qa.foundry.application.contract.api;

/**
 * Refusal: the source of an audited contract no longer holds it, or does not
 * answer (E1.9): it cannot be corrected until it is audited again. Names the
 * contract key; the entry point picks the message.
 */
public final class ContractNoLongerFound extends RuntimeException {
   private final String contract;

   public ContractNoLongerFound(String contract) {
      super("ContractNoLongerFound");
      this.contract = contract;
   }

   public String contract() {
      return contract;
   }
}
