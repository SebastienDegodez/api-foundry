package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;
import java.util.List;
import java.util.function.Consumer;

/**
 * The journal of the AI calls, one per team space (§11 Audit, §11 Isolation):
 * every call is kept with its input, skill, score and model version.
 */
public interface AiUsageJournal {
   /**
    * Keeps this call in the team space's journal; false when it cannot be kept,
    * and the call's answer is then not used (no AI call without its trace).
    */
   boolean record(TeamSpaceId teamSpaceId, AiCalled call);

   /**
    * Gives the reader each call the team space's journal keeps since this time,
    * oldest first, one at a time; false when the journal cannot be read whole.
    */
   boolean read(TeamSpaceId teamSpaceId, Instant since, Consumer<AiCallEntry> reader);

   /** The team spaces whose journal holds a call. */
   List<TeamSpaceId> teamSpaces();
}
