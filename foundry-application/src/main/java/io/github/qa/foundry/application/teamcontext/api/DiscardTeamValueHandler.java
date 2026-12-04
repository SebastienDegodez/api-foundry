package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.MemoryJournal;
import io.github.qa.foundry.domain.teamcontext.LearnedValue;
import io.github.qa.foundry.domain.teamcontext.LearnedValueNotFound;
import io.github.qa.foundry.domain.teamcontext.MemoryEntry;

/**
 * Handles {@link DiscardTeamValue} (E4.7): appends
 * {@code LearnedValueDiscarded} to the team space's memory journal, after which
 * neither the team memory nor the traffic proposes that value for that field.
 * The caller, Test design, discards only a value it proposes; a field or a
 * value out of the bounds of the memory is refused with
 * {@link LearnedValueNotFound}.
 */
public final class DiscardTeamValueHandler {
   private final MemoryJournal journal;

   public DiscardTeamValueHandler(MemoryJournal journal) {
      this.journal = journal;
   }

   public void handle(DiscardTeamValue command) {
      LearnedValue discarded = LearnedValue.named(command.field(), command.value())
            .orElseThrow(() -> new LearnedValueNotFound(command.field(), command.value()));
      journal.record(command.teamSpaceId(), MemoryEntry.discarded(discarded), command.author());
   }
}
