package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.MemoryJournal;
import java.util.List;

/** Handles {@link RetrieveDiscardedValues}. */
public final class RetrieveDiscardedValuesHandler {
   public RetrieveDiscardedValuesHandler(MemoryJournal journal) {
   }

   public List<DiscardedValue> handle(RetrieveDiscardedValues query) {
      return List.of();
   }
}
