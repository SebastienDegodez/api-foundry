package io.github.qa.foundry.application.proposal.command;

/**
 * Refusal: no finding of the contract is corrected, so there is no line to
 * change and no pull request to open (E1.15). Names the contract key.
 */
public final class ContractCorrectionEmpty extends RuntimeException {
   private final String contract;

   public ContractCorrectionEmpty(String contract) {
      super("ContractCorrectionEmpty");
      this.contract = contract;
   }

   public String contract() {
      return contract;
   }
}
