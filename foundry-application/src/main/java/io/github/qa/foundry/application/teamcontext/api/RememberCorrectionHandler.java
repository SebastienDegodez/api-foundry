package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.application.teamcontext.port.MemoryJournal;
import io.github.qa.foundry.domain.teamcontext.LearnedValue;
import io.github.qa.foundry.domain.teamcontext.MemoryEntry;

/**
 * Handles {@link RememberCorrection} for Proposal and decision, once a
 * correction is journaled and committed (E4.2, PRD H1): the corrected value is
 * one more confirmation of its field in the team space's memory journal
 * ({@code LearnedValueConfirmed}). A correction that teaches nothing (a
 * credential field, a masked or secret value, a structure, a path or value out
 * of bounds) or a value the team discarded appends nothing, and never refuses
 * the correction.
 */
public final class RememberCorrectionHandler {
   private final MemoryJournal journal;

   public RememberCorrectionHandler(MemoryJournal journal) {
      this.journal = journal;
   }

   public void handle(RememberCorrection command) {
      LearnedValue.corrected(command.path(), command.value())
            .filter(learned -> !journal.memory(command.teamSpaceId()).discards(learned)).ifPresent(learned -> journal
                  .record(command.teamSpaceId(), MemoryEntry.confirmed(learned, command.proposal()), command.author()));
   }
}
