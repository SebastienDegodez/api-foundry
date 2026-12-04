package io.github.qa.foundry.application.teamcontext.command;

import io.github.qa.foundry.application.teamcontext.port.MemoryJournal;
import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.domain.teamcontext.LearnedValue;
import io.github.qa.foundry.domain.teamcontext.LearnedValueNotFound;
import io.github.qa.foundry.domain.teamcontext.MemoryEntry;
import io.github.qa.foundry.domain.teamcontext.MemoryFiles;

/**
 * Handles {@link DiscardLearnedValue} (E4.2): only a value the team space's
 * memory proposes is discarded ({@code LearnedValueDiscarded}), after which it
 * is never proposed again; any other, another team space's included, is refused
 * with {@link LearnedValueNotFound} and nothing is appended (§11 Isolation).
 */
public final class DiscardLearnedValueHandler {
   private final MemoryJournal journal;
   private final TeamFolder folder;

   public DiscardLearnedValueHandler(MemoryJournal journal, TeamFolder folder) {
      this.journal = journal;
      this.folder = folder;
   }

   public void handle(DiscardLearnedValue command) {
      MemoryFiles promoted = new MemoryFiles(folder.readMemory(command.teamSpaceId()));
      LearnedValue proposed = LearnedValue.named(command.field(), command.value())
            .filter(learned -> journal.memory(command.teamSpaceId()).proposal(learned, promoted).isPresent())
            .orElseThrow(() -> new LearnedValueNotFound(command.field(), command.value()));
      journal.record(command.teamSpaceId(), MemoryEntry.discarded(proposed), command.author());
   }
}
