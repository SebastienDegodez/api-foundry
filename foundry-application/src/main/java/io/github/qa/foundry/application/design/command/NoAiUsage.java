package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.AiCallEntry;
import io.github.qa.foundry.application.design.port.AiCalled;
import io.github.qa.foundry.application.design.port.AiUsageJournal;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * The AI usage journal of an instance that enables no engine, such as the CLI:
 * no call is ever made, so none is kept.
 */
final class NoAiUsage implements AiUsageJournal {
   @Override
   public void record(TeamSpaceId teamSpaceId, AiCalled call) {
      // No engine, no call to keep.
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
