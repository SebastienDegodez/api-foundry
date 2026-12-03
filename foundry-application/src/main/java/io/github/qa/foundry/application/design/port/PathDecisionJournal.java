package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.PathPatternDecided;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * The path decisions of each team space, an append-only journal (E2.12, PRD §11
 * Audit): a team space reads only its own (§11 Isolation).
 */
public interface PathDecisionJournal {
   /** Keeps this decision in the team space's journal. */
   void record(TeamSpaceId teamSpaceId, PathPatternDecided decided);

   /**
    * The decisions the team space's journal holds, in the order they were kept.
    */
   List<PathPatternDecided> decisions(TeamSpaceId teamSpaceId);
}
