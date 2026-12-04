package io.github.qa.foundry.application.contract.api;

import java.util.List;

/**
 * Published read model: the contract text with the links added, every other
 * line as written, and the links that could not be added (E3.7, E1.15).
 * Evolution rule: additions only.
 */
public record ContractLinksProposal(String revised, List<ProposedLinkView> refused) {
   public ContractLinksProposal {
      refused = List.copyOf(refused);
   }
}
