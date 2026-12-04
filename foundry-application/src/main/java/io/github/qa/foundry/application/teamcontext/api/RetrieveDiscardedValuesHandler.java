package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.MemoryJournal;
import java.util.List;

/**
 * Handles {@link RetrieveDiscardedValues}: the values the team space's memory
 * journal keeps discarded for good, from the team memory or from the traffic,
 * as plain records, in journal order (E4.2, E4.7). Only the caller's team space
 * is read (§11 Isolation).
 */
public final class RetrieveDiscardedValuesHandler {
   private final MemoryJournal journal;

   public RetrieveDiscardedValuesHandler(MemoryJournal journal) {
      this.journal = journal;
   }

   public List<DiscardedValue> handle(RetrieveDiscardedValues query) {
      return journal.memory(query.teamSpaceId()).discarded().stream()
            .map(value -> new DiscardedValue(value.field().name(), value.value().text())).toList();
   }
}
