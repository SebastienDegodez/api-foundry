package io.github.qa.foundry.application.proposal.command;

/**
 * Refusal: the contract, its audit or its correction changed since the person
 * previewed it, so the pull request would not hold the patch she read (E1.15,
 * E2.4). Nothing is written; she previews it again. Names the contract key.
 */
public final class ContractCorrectionOutdated extends RuntimeException {
   private final String contract;

   public ContractCorrectionOutdated(String contract) {
      super("ContractCorrectionOutdated");
      this.contract = contract;
   }

   public String contract() {
      return contract;
   }
}
