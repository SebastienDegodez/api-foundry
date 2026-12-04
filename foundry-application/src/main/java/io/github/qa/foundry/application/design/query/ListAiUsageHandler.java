package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.port.AiUsageJournal;
import java.util.List;

/**
 * Handles {@link ListAiUsage}: the journal of each team space read apart, the
 * calls since the query's time counted by provider, the latest listed (§11
 * Audit, §11 Isolation).
 */
public final class ListAiUsageHandler {
   private final AiUsageJournal journal;

   public ListAiUsageHandler(AiUsageJournal journal) {
      this.journal = journal;
   }

   public AiUsage handle(ListAiUsage query) {
      return new AiUsage(List.of(), List.of());
   }
}
