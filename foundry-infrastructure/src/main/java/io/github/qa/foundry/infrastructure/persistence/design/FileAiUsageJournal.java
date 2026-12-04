package io.github.qa.foundry.infrastructure.persistence.design;

import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.application.design.port.AiCalled;
import io.github.qa.foundry.application.design.port.AiUsageJournal;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.nio.file.Path;
import java.time.Clock;
import java.util.List;

/**
 * The AI calls of each team space, kept on disk (§11 Audit): one JSON object
 * per line in {@code <directory>/<team space>/ai-calls.jsonl}.
 */
public final class FileAiUsageJournal implements AiUsageJournal {
   public FileAiUsageJournal(Path directory, Clock clock) {
   }

   @Override
   public void record(TeamSpaceId teamSpaceId, AiCalled call) {
   }

   @Override
   public List<AiCallEntry> calls(TeamSpaceId teamSpaceId) {
      return List.of();
   }

   @Override
   public List<TeamSpaceId> teamSpaces() {
      return List.of();
   }
}
