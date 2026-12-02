package io.github.qa.foundry.application.proposal.query;

import java.util.List;

/**
 * Read model of the decision journal: its entries, most recent first (E1.13).
 */
public record DecisionHistory(List<DecisionEntry> entries) {
   public DecisionHistory {
      entries = List.copyOf(entries);
   }
}
