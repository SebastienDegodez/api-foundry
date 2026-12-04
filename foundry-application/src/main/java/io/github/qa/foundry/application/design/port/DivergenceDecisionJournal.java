package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.DivergenceDecided;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * The divergence decisions of each team space, an append-only journal (E2.10,
 * principle 1, PRD §11 Audit): a team space reads only its own (§11 Isolation).
 */
public interface DivergenceDecisionJournal {
   /** Keeps this decision in the team space's journal. */
   void record(TeamSpaceId teamSpaceId, DivergenceDecided decided);

   /**
    * The decisions the team space's journal holds, in the order they were kept; at
    * most the {@code limit} first, a line it cannot read left out.
    */
   List<DivergenceDecided> decisions(TeamSpaceId teamSpaceId, int limit);
}
