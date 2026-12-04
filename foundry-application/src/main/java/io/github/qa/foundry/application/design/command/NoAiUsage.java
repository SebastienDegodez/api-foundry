package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.application.design.port.AiCalled;
import io.github.qa.foundry.application.design.port.AiUsageJournal;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;
import java.util.List;
import java.util.function.Consumer;

/**
 * The AI usage journal of an instance that enables no engine, such as the CLI:
 * no call is ever made, so none is kept.
 */
final class NoAiUsage implements AiUsageJournal {
   @Override
   public boolean record(TeamSpaceId teamSpaceId, AiCalled call) {
      return true;
   }

   @Override
   public boolean read(TeamSpaceId teamSpaceId, Instant since, Consumer<AiCallEntry> reader) {
      return true;
   }

   @Override
   public List<TeamSpaceId> teamSpaces() {
      return List.of();
   }
}
