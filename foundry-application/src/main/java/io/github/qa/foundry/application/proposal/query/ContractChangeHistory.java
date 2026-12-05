package io.github.qa.foundry.application.proposal.query;

import io.github.qa.foundry.domain.proposal.ContractChangeDelivered;
import java.util.List;

/**
 * Read Model: the pull requests of the contract changes of a team space, most
 * recent first (E1.13, PRD §19 Vue d'ensemble, zone 8).
 */
public record ContractChangeHistory(List<ContractChangeDelivered> deliveries) {
   public ContractChangeHistory {
      deliveries = List.copyOf(deliveries);
   }
}
