package io.github.qa.foundry.application.proposal.api;

import java.util.List;

/**
 * Published read model: whether a proposal may leave Foundry, and the verdict
 * of each check of E1.10 in catalogue order.
 */
public record DeliveryVerdict(boolean deliverable, List<CheckVerdict> checks) {
   public DeliveryVerdict {
      checks = List.copyOf(checks);
   }
}
