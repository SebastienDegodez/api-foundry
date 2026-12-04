package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * What a consolidation tells besides its document: its operations, the calls it
 * left out.
 */
public record ConsolidationReport(List<ConsolidatedOperation> operations, PendingCalls pending) {
   public ConsolidationReport {
      operations = List.copyOf(operations);
   }
}
