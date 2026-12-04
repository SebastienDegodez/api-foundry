package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * What a consolidation tells besides its document: its operations, the calls it
 * left out.
 */
public record ConsolidationReport(List<ConsolidatedOperation> operations, Unread unread) {
   public ConsolidationReport {
      operations = List.copyOf(operations);
   }

   public PendingCalls pending() {
      return unread.pending();
   }

   public Omissions omissions() {
      return unread.omissions();
   }
}
