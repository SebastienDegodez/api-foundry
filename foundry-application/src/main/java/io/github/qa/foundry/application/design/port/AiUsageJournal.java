package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * The journal of the AI calls, one per team space (§11 Audit, §11 Isolation):
 * every call is kept with its input, skill, score and model version.
 */
public interface AiUsageJournal {
   /** Keeps this call in the team space's journal. */
   void record(TeamSpaceId teamSpaceId, AiCalled call);

   /** The latest calls the team space's journal holds, oldest first. */
   List<AiCallEntry> calls(TeamSpaceId teamSpaceId);

   /** The team spaces whose journal holds a call. */
   List<TeamSpaceId> teamSpaces();
}
