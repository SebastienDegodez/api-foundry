package io.github.qa.foundry.application.proposal.command;

/**
 * Refusal: the contract was read in Microcks, not in the team's repository
 * (E2.4): Foundry changes only the primary source, through a pull request, and
 * never writes to Microcks. Names the contract key.
 */
public final class ContractNotInRepository extends RuntimeException {
   private final String contract;

   public ContractNotInRepository(String contract) {
      super("ContractNotInRepository");
      this.contract = contract;
   }

   public String contract() {
      return contract;
   }
}
