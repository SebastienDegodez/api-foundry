package io.github.qa.foundry.application.contract.api;

import java.util.List;

/**
 * Query of the open host service: the minimal patch that adds these links,
 * deduced from traffic, to this contract text (E3.7, E1.15). Nothing is
 * written.
 */
public record ProposeContractLinks(String contract, List<ProposedLinkView> links) {
   public ProposeContractLinks {
      links = List.copyOf(links);
   }
}
