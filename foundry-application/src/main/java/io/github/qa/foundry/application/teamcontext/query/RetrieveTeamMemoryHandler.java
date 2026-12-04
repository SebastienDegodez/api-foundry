package io.github.qa.foundry.application.teamcontext.query;

import io.github.qa.foundry.application.teamcontext.port.MemoryJournal;
import io.github.qa.foundry.application.teamcontext.port.TeamFolder;
import io.github.qa.foundry.application.teamcontext.query.TeamMemoryOverview.PromotedFile;
import io.github.qa.foundry.application.teamcontext.query.TeamMemoryOverview.ProposedValue;
import io.github.qa.foundry.domain.teamcontext.Confirmations;
import io.github.qa.foundry.domain.teamcontext.MemoryFiles;
import io.github.qa.foundry.domain.teamcontext.TeamDictionary;

/**
 * Handles {@link RetrieveTeamMemory} (E4.2): the values the team space's memory
 * proposes for promotion, at most {@value #SHOWN}, and its promoted files, read
 * again from {@code .foundry/memory/}. Only the caller's team space is read
 * (§11 Isolation).
 */
public final class RetrieveTeamMemoryHandler {
   static final int SHOWN = 50;

   private final MemoryJournal journal;
   private final TeamFolder folder;

   public RetrieveTeamMemoryHandler(MemoryJournal journal, TeamFolder folder) {
      this.journal = journal;
      this.folder = folder;
   }

   public TeamMemoryOverview handle(RetrieveTeamMemory query) {
      MemoryFiles promoted = new MemoryFiles(folder.readMemory(query.teamSpaceId()));
      return new TeamMemoryOverview(
            journal.memory(query.teamSpaceId()).proposals(promoted).stream().limit(SHOWN)
                  .map(proposal -> new ProposedValue(proposal.value().field().name(), proposal.value().value().text(),
                        proposal.confirmations().count()))
                  .toList(),
            promoted.files().stream().map(RetrieveTeamMemoryHandler::file).toList(), Confirmations.threshold().count());
   }

   private static PromotedFile file(TeamDictionary file) {
      return new PromotedFile(file.name().value(), file.field(), file.values().size());
   }
}
