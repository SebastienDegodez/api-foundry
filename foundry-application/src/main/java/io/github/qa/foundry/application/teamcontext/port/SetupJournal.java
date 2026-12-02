package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.SetupAuthor;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;

/**
 * The audit of first launches (E5.6, §11 Audit): who set a team space up, when,
 * and with which choices; appended, never rewritten.
 */
@FunctionalInterface
public interface SetupJournal {
   void record(TeamSpaceId teamSpaceId, SetupAuthor author, TeamSetup setup);
}
