package io.github.qa.foundry.application.proposal.query;

/**
 * No link is proposed any more, or the patched contract is not the one the
 * person previewed (the traffic, the team's links, the features or the contract
 * changed): nothing is downloaded, the person previews again (E3.7).
 */
public final class ContractLinksOutdated extends RuntimeException {
   private final String contract;

   public ContractLinksOutdated(String contract) {
      super("The links proposed to " + contract + " changed since they were previewed");
      this.contract = contract;
   }

   public String contract() {
      return contract;
   }
}
